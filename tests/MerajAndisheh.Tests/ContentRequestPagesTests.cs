using System.Text.RegularExpressions;
using System.Xml.Linq;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>
/// مرحله‌ی ۱۷: صفحه‌های درخواست محتوا متن فارسی ثابت ندارند، همه‌ی کلیدهای resx موجودند، و دسترسی و ماژول درست قفل شده است.
/// (پروژه‌ی تست به پروژه‌ی Web ارجاع ندارد؛ پس مثل تست‌های مرحله‌های قبل فایل‌ها خوانده می‌شود.)
/// </summary>
public class ContentRequestPagesTests
{
    private static readonly string WebDir = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web");

    private static readonly string[] Views =
    [
        Path.Combine("Pages", "Requests", "Index.cshtml"),
        Path.Combine("Areas", "Admin", "Pages", "Requests", "Index.cshtml"),
        Path.Combine("Areas", "Admin", "Pages", "Requests", "Detail.cshtml")
    ];

    private static Dictionary<string, string> Resources()
        => XDocument.Load(Path.Combine(WebDir, "Resources", "SharedResource.resx")).Descendants("data")
            .ToDictionary(d => d.Attribute("name")!.Value, d => d.Element("value")!.Value, StringComparer.Ordinal);

    private static string StripComments(string text)
    {
        text = Regex.Replace(text, @"@\*.*?\*@", string.Empty, RegexOptions.Singleline);
        return Regex.Replace(text, @"//[^\r\n]*", string.Empty);
    }

    [Fact]
    public void Views_HaveNoHardcodedPersianText()
    {
        foreach (var view in Views)
        {
            var text = StripComments(File.ReadAllText(Path.Combine(WebDir, view)));
            Assert.DoesNotContain(text, c => c is >= '\u0600' and <= '\u06FF');
        }
    }

    [Fact]
    public void EveryResourceKeyUsedByTheViewsAndTheLayoutAndProfile_Exists()
    {
        var keys = Resources();
        var files = Views.Concat(
        [
            Path.Combine("Pages", "Account", "Profile.cshtml"),
            Path.Combine("Pages", "Shared", "_Layout.cshtml")
        ]);

        var used = files
            .SelectMany(v => Regex.Matches(File.ReadAllText(Path.Combine(WebDir, v)), "L\\[\"([A-Za-z0-9_.]+)\"\\s*[\\],]").Select(m => m.Groups[1].Value))
            .Distinct()
            .ToList();

        Assert.NotEmpty(used);
        Assert.Contains("Requests.Title", used);

        var missing = used.Where(k => !keys.ContainsKey(k)).ToList();
        Assert.True(missing.Count == 0, "Missing resx keys: " + string.Join(", ", missing));
    }

    [Fact]
    public void EveryStatusAndSubmitError_HasAPersianMessage()
    {
        var keys = Resources();

        foreach (var status in Enum.GetValues<ContentRequestStatus>()) Assert.Contains("Requests.Status." + status, keys.Keys);

        foreach (var result in Enum.GetValues<ContentRequestSubmitStatus>().Where(s => s != ContentRequestSubmitStatus.Created))
        {
            Assert.Contains("Requests.Error." + result, keys.Keys);
        }
    }

    [Fact]
    public void TheLimitMessages_TellTheUserTheLimit()
    {
        var keys = Resources();

        Assert.Contains("{0}", keys["Requests.Error.LimitReached"]);
        Assert.Contains("{0}", keys["Requests.Limit.Info"]);
        Assert.Contains("{0}", keys["Requests.Error.TitleTooLong"]);
        Assert.Contains("{0}", keys["Requests.Error.DescriptionTooLong"]);
    }

    [Fact]
    public void PublicPage_RequiresLogin_AndTheModule()
    {
        var text = File.ReadAllText(Path.Combine(WebDir, "Pages", "Requests", "Index.cshtml.cs"));

        Assert.Contains("[Authorize]", text);
        Assert.Contains("[RequireFeature(FeatureKeys.ContentRequests)]", text);
    }

    [Fact]
    public void EveryPanelPage_UsesTheRequestsPolicy_AndTheModule()
    {
        var folder = Path.Combine(WebDir, "Areas", "Admin", "Pages", "Requests");
        var files = Directory.GetFiles(folder, "*.cshtml.cs", SearchOption.AllDirectories);

        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            Assert.True(text.Contains("[Authorize(Policy = PermissionKeys.Requests)]"), $"{Path.GetFileName(file)} has no requests policy");
            Assert.True(text.Contains("[RequireFeature(FeatureKeys.ContentRequests)]"), $"{Path.GetFileName(file)} is not behind the module");
        }
    }

    [Fact]
    public void ThePublicPageNeverShowsTheUsersLinkAsAClickableAnchor()
    {
        // لینک پیشنهادی کاربر در فهرست خودش متن ساده است (ایمنی کودک)
        var text = StripComments(File.ReadAllText(Path.Combine(WebDir, "Pages", "Requests", "Index.cshtml")));

        Assert.DoesNotContain("href=\"@item.Link", text);
        Assert.DoesNotContain("href=\"@Model.Input.Link", text);
    }
}
