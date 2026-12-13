using System.Text.RegularExpressions;
using System.Xml.Linq;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>
/// مرحله‌ی ۱۹: صفحه‌ی داشبورد و اسلایدر انیمیشن‌دار. (پروژه‌ی تست به Web ارجاع ندارد؛ پس فایل‌ها خوانده می‌شود.)
/// </summary>
public class DashboardPagesFilesTests
{
    private static readonly string WebDir = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web");

    private static string Read(params string[] relative) => File.ReadAllText(Path.Combine(new[] { WebDir }.Concat(relative).ToArray()));

    private static Dictionary<string, string> Resources()
        => XDocument.Load(Path.Combine(WebDir, "Resources", "SharedResource.resx")).Descendants("data")
            .ToDictionary(d => d.Attribute("name")!.Value, d => d.Element("value")!.Value, StringComparer.Ordinal);

    private static string StripComments(string text)
    {
        text = Regex.Replace(text, @"@\*.*?\*@", string.Empty, RegexOptions.Singleline);
        return Regex.Replace(text, @"//[^\r\n]*", string.Empty);
    }

    [Fact]
    public void TheDashboardView_HasNoHardcodedPersianText()
    {
        var text = StripComments(Read("Areas", "Admin", "Pages", "Dashboard", "Index.cshtml"));

        Assert.True(!text.Any(c => c is >= '\u0600' and <= '\u06FF'), "Dashboard view has hardcoded Persian text");
    }

    [Fact]
    public void EveryResourceKeyUsedByTheDashboard_Exists()
    {
        var keys = Resources();
        var used = Regex.Matches(Read("Areas", "Admin", "Pages", "Dashboard", "Index.cshtml"), "L\\[\"([A-Za-z0-9_.]+)\"\\s*[\\],]")
            .Select(m => m.Groups[1].Value)
            .Distinct()
            .ToList();

        Assert.Contains("Panel.Dashboard.Heading", used);

        var missing = used.Where(k => !keys.ContainsKey(k)).ToList();
        Assert.True(missing.Count == 0, "Missing resx keys: " + string.Join(", ", missing));
        Assert.Contains("Panel.Menu.Dashboard", keys.Keys);
    }

    [Fact]
    public void EveryRangeError_HasAMessage_AndTheLimitedOnesCarryTheirLimit()
    {
        var keys = Resources();

        foreach (var error in Enum.GetValues<DashboardRangeError>()) Assert.Contains("Panel.Dashboard.Error." + error, keys.Keys);

        Assert.Contains("{0}", keys["Panel.Dashboard.Error.TooLong"]);
        Assert.Contains("{0}", keys["Panel.Dashboard.Daily.Note"]);
        Assert.Contains("{0}", keys["Panel.Dashboard.Weekly.Note"]);
    }

    [Fact]
    public void TheDashboardPage_IsBehindTheDashboardPolicy()
    {
        var model = Read("Areas", "Admin", "Pages", "Dashboard", "Index.cshtml.cs");

        Assert.Contains("[Authorize(Policy = PermissionKeys.Dashboard)]", model);
        Assert.Contains("@page \"/admin/dashboard\"", Read("Areas", "Admin", "Pages", "Dashboard", "Index.cshtml"));
    }

    [Fact]
    public void TheDashboard_UsesNoNegativeNumbersInForms()
    {
        // درس مرحله‌ی ۱۸ب: عدد منفی در فرم/نشانی با فرهنگ فارسی خراب می‌شود
        var view = Read("Areas", "Admin", "Pages", "Dashboard", "Index.cshtml");

        Assert.DoesNotContain("value=\"-", view);
    }

    [Fact]
    public void TheSlider_Animates_RespectsReducedMotion_AndSupportsSwipe()
    {
        var script = Read("wwwroot", "js", "hero-slider.js");

        Assert.Contains(".animate(", script);
        Assert.Contains("translateX", script);
        Assert.Contains("600", script);
        Assert.Contains("prefers-reduced-motion", script);
        Assert.Contains("touchstart", script);
        Assert.Contains("touchend", script);
        Assert.Contains("passive: true", script);
    }

    [Fact]
    public void TheSliderViewport_ClipsTheSlidingSlides_AndKeepsVerticalScrolling()
    {
        var css = Read("wwwroot", "css", "home.css");

        Assert.Contains("overflow: hidden", css);
        Assert.Contains("touch-action: pan-y", css);
    }

    [Fact]
    public void HomeAssets_StillNeverMentionTheManagementArea()
    {
        foreach (var file in new[] { Path.Combine("wwwroot", "js", "hero-slider.js"), Path.Combine("wwwroot", "css", "home.css") })
        {
            Assert.DoesNotContain("admin", File.ReadAllText(Path.Combine(WebDir, file)), StringComparison.OrdinalIgnoreCase);
        }
    }
}
