using System.Text.RegularExpressions;
using System.Xml.Linq;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>
/// مرحله‌ی ۱۸: صفحه‌ی اصلی، صفحه‌ی ثابت، فوتر و پنل «ظاهر و جانمایی» متن فارسی ثابت ندارند، همه‌ی کلیدهای resx موجودند
/// و دسترسی درست قفل شده است. (پروژه‌ی تست به Web ارجاع ندارد؛ پس مثل مرحله‌های قبل فایل‌ها خوانده می‌شود.)
/// </summary>
public class HomePagesFilesTests
{
    private static readonly string WebDir = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web");
    private static readonly string PanelDir = Path.Combine("Areas", "Admin", "Pages");

    private static readonly string[] Views =
    [
        Path.Combine("Pages", "Index.cshtml"),
        Path.Combine("Pages", "Shared", "_HeroSlider.cshtml"),
        Path.Combine("Pages", "Shared", "_ContentShelf.cshtml"),
        Path.Combine("Pages", "Info", "Show.cshtml"),
        Path.Combine(PanelDir, "Appearance", "Index.cshtml"),
        Path.Combine(PanelDir, "Appearance", "Slides", "Index.cshtml"),
        Path.Combine(PanelDir, "Appearance", "Shelves", "Index.cshtml"),
        Path.Combine(PanelDir, "Appearance", "InfoPages", "Index.cshtml"),
        Path.Combine(PanelDir, "Shared", "_AppearanceNav.cshtml")
    ];

    private static Dictionary<string, string> Resources()
        => XDocument.Load(Path.Combine(WebDir, "Resources", "SharedResource.resx")).Descendants("data")
            .ToDictionary(d => d.Attribute("name")!.Value, d => d.Element("value")!.Value, StringComparer.Ordinal);

    private static string StripComments(string text)
    {
        text = Regex.Replace(text, @"@\*.*?\*@", string.Empty, RegexOptions.Singleline);
        return Regex.Replace(text, @"//[^\r\n]*", string.Empty);
    }

    private static string Read(params string[] relative) => File.ReadAllText(Path.Combine(new[] { WebDir }.Concat(relative).ToArray()));

    [Fact]
    public void Views_HaveNoHardcodedPersianText()
    {
        foreach (var view in Views)
        {
            var text = StripComments(File.ReadAllText(Path.Combine(WebDir, view)));
            Assert.True(!text.Any(c => c is >= '\u0600' and <= '\u06FF'), $"{view} has hardcoded Persian text");
        }
    }

    [Fact]
    public void EveryResourceKeyUsedByTheViewsAndTheLayout_Exists()
    {
        var keys = Resources();
        var files = Views.Concat([Path.Combine("Pages", "Shared", "_Layout.cshtml")]);

        var used = files
            .SelectMany(v => Regex.Matches(File.ReadAllText(Path.Combine(WebDir, v)), "L\\[\"([A-Za-z0-9_.]+)\"\\s*[\\],]").Select(m => m.Groups[1].Value))
            .Distinct()
            .ToList();

        Assert.Contains("Home.Hero.Label", used);
        Assert.Contains("Panel.Home.Slides", used);

        var missing = used.Where(k => !keys.ContainsKey(k)).ToList();
        Assert.True(missing.Count == 0, "Missing resx keys: " + string.Join(", ", missing));
    }

    [Fact]
    public void EveryShelfTypeAndHomeError_HasAPersianMessage()
    {
        var keys = Resources();

        foreach (var type in Enum.GetValues<HomeShelfType>()) Assert.Contains("Panel.Home.ShelfType." + type, keys.Keys);
        foreach (var error in Enum.GetValues<HomeError>()) Assert.Contains("Panel.Home.Error." + error, keys.Keys);
    }

    [Fact]
    public void TheLimitedMessages_CarryTheirLimit()
    {
        var keys = Resources();

        foreach (var key in new[] { "TitleTooLong", "SubtitleTooLong", "LinkTooLong", "SlugInvalid", "BodyTooLong" })
        {
            Assert.Contains("{0}", keys["Panel.Home.Error." + key]);
        }
    }

    [Fact]
    public void EveryPanelPage_UsesTheLayoutPolicy()
    {
        var folder = Path.Combine(WebDir, PanelDir, "Appearance");
        var files = Directory.GetFiles(folder, "*.cshtml.cs", SearchOption.AllDirectories);

        Assert.Equal(4, files.Length);

        foreach (var file in files)
        {
            Assert.True(File.ReadAllText(file).Contains("[Authorize(Policy = PermissionKeys.Layout)]"), $"{Path.GetFileName(file)} has no layout policy");
        }
    }

    [Fact]
    public void TheSlideForm_IsMultipart_AndTheUploadHasItsRequestLimits()
    {
        Assert.Contains("enctype=\"multipart/form-data\"", Read(PanelDir, "Appearance", "Slides", "Index.cshtml"));

        var model = Read(PanelDir, "Appearance", "Slides", "Index.cshtml.cs");
        Assert.Contains("[RequestSizeLimit(UploadHttpLimits.MaxRequestBytes)]", model);
        Assert.Contains("[RequestFormLimits(MultipartBodyLengthLimit = UploadHttpLimits.MaxRequestBytes)]", model);
    }

    [Fact]
    public void TheMoveButtons_SendUpAndDown_NeverNegativeNumbers()
    {
        // «-1» در فرهنگ فارسی (علامت منفی متفاوت) به عدد تبدیل نمی‌شد و «بالا» کار نمی‌کرد
        foreach (var page in new[] { "Slides", "Shelves", "InfoPages" })
        {
            var view = Read(PanelDir, "Appearance", page, "Index.cshtml");
            Assert.Contains("name=\"direction\" value=\"up\"", view);
            Assert.Contains("name=\"direction\" value=\"down\"", view);
            Assert.DoesNotContain("value=\"-1\"", view);

            var model = Read(PanelDir, "Appearance", page, "Index.cshtml.cs");
            Assert.Contains("string? direction", model);
            Assert.Contains("ReorderRules.ParseDirection(direction)", model);
        }
    }

    [Fact]
    public void TheSlideForm_OffersSeveralAgeGroups_AsCheckboxes()
    {
        var view = Read(PanelDir, "Appearance", "Slides", "Index.cshtml");

        Assert.Contains("type=\"checkbox\" name=\"Input.AgeGroupIds\"", view);
        Assert.DoesNotContain("Input.AgeGroupId\"", view.Replace("Input.AgeGroupIds\"", string.Empty));
    }

    [Fact]
    public void TheFooter_ListsTheStaticPages_AndHasNoPlaceholderLinks()
    {
        var layout = Read("Pages", "Shared", "_Layout.cshtml");

        Assert.Contains("GetFooterLinksAsync", layout);
        Assert.Contains("href=\"/p/@footerPage.Slug\"", layout);

        var footer = layout[layout.IndexOf("<footer", StringComparison.Ordinal)..];
        Assert.DoesNotContain("href=\"#\"", footer);
    }

    [Fact]
    public void TheStaticPagePage_SanitizesTheBodyAgain_AndIsRoutedUnderP()
    {
        Assert.Contains("@page \"/p/{slug}\"", Read("Pages", "Info", "Show.cshtml"));
        Assert.Contains("sanitizer.Sanitize", Read("Pages", "Info", "Show.cshtml.cs"));
    }

    [Fact]
    public void TheSlider_StopsForReducedMotion_AndOnlyLoadsWhenThereAreSeveralSlides()
    {
        var script = Read("wwwroot", "js", "hero-slider.js");
        Assert.Contains("prefers-reduced-motion", script);
        Assert.Contains("data-interval", script);

        var home = Read("Pages", "Index.cshtml");
        Assert.Contains("view.Slides.Count > 1", home);
        Assert.Contains("hero-slider.js", home);

        Assert.Contains("data-interval=\"6000\"", Read("Pages", "Shared", "_HeroSlider.cshtml"));
    }

    [Fact]
    public void HomeAssets_NeverMentionTheManagementArea()
    {
        // بخش عمومی نباید هیچ اشاره‌ای به پنل مدیریت داشته باشد (مرحله‌ی ۵ و ۱۸)
        foreach (var file in new[] { Path.Combine("wwwroot", "js", "hero-slider.js"), Path.Combine("wwwroot", "css", "home.css") })
        {
            Assert.DoesNotContain("admin", File.ReadAllText(Path.Combine(WebDir, file)), StringComparison.OrdinalIgnoreCase);
        }
    }
}
