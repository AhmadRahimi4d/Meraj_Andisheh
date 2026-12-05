using System.Text.RegularExpressions;
using System.Xml.Linq;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>
/// مرحله‌ی ۱۳: قاعده‌ی ثابت پروژه ← متن‌های رابط از resx می‌آیند. صفحه‌ی جزئیات و پخش‌کننده متن فارسی ثابت ندارند
/// (کامنت‌ها مستثنا هستند) و هر کلید استفاده‌شده در resx هست.
/// </summary>
public class DetailPagesResourceTests
{
    private static readonly string WebDir = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web");

    private static readonly string[] Views =
    [
        Path.Combine("Pages", "Content", "Detail.cshtml"),
        Path.Combine("Pages", "Shared", "_ContentPlayer.cshtml"),
        Path.Combine("Pages", "Shared", "_ContentDownloads.cshtml"),
        Path.Combine("Pages", "Download", "Index.cshtml"),
        Path.Combine("Pages", "Shared", "_ContentReactions.cshtml"),
        Path.Combine("Pages", "Account", "Profile.cshtml"),
        Path.Combine("Pages", "Shared", "_ContentComments.cshtml"),
        Path.Combine("Areas", "Admin", "Pages", "Comments", "Index.cshtml"),
        Path.Combine("Areas", "Admin", "Pages", "Comments", "Reports.cshtml"),
        Path.Combine("Areas", "Admin", "Pages", "Comments", "Words.cshtml"),
        Path.Combine("Areas", "Admin", "Pages", "Shared", "_CommentsNav.cshtml")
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
    public void DetailViews_HaveNoHardcodedPersianText()
    {
        foreach (var view in Views)
        {
            var text = StripComments(File.ReadAllText(Path.Combine(WebDir, view)));
            Assert.DoesNotContain(text, c => c is >= '\u0600' and <= '\u06FF');
        }
    }

    [Fact]
    public void EveryResourceKeyUsedByTheDetailViews_Exists()
    {
        var keys = Resources();
        var used = Views
            .SelectMany(v => Regex.Matches(File.ReadAllText(Path.Combine(WebDir, v)), "L\\[\"([A-Za-z0-9_.]+)\"\\s*[\\],]").Select(m => m.Groups[1].Value))
            .Distinct()
            .ToList();

        Assert.NotEmpty(used);

        var missing = used.Where(k => !keys.ContainsKey(k)).ToList();
        Assert.True(missing.Count == 0, "Missing resource keys: " + string.Join(", ", missing));
    }

    [Fact]
    public void EveryFileSizeUnit_HasAPersianName()
    {
        var keys = Resources();

        foreach (var unit in Enum.GetValues<FileSizeUnit>()) Assert.Contains("Detail.Size." + unit, keys.Keys);
    }

    [Fact]
    public void DownloadErrorKeys_UsedByThePageModel_Exist()
    {
        var keys = Resources();
        var model = File.ReadAllText(Path.Combine(WebDir, "Pages", "Download", "Index.cshtml.cs"));
        var used = Regex.Matches(model, "\"(Download\\.Error\\.[A-Za-z]+)\"").Select(m => m.Groups[1].Value).Distinct().ToList();

        Assert.Contains("Download.Error.Expired", used);
        Assert.Contains("Download.Error.WrongUser", used);
        foreach (var key in used) Assert.Contains(key, keys.Keys);
    }

    [Fact]
    public void ProfilePageModel_ResourceKeys_Exist()
    {
        var keys = Resources();
        var model = File.ReadAllText(Path.Combine(WebDir, "Pages", "Account", "Profile.cshtml.cs"));
        var used = Regex.Matches(model, "\"((?:Profile|Detail\\.Reactions)\\.[A-Za-z.]+)\"").Select(m => m.Groups[1].Value).Distinct().ToList();

        Assert.Contains("Profile.Saved", used);
        Assert.Contains("Profile.Delete.NotAllowed", used);
        foreach (var key in used) Assert.Contains(key, keys.Keys);
    }

    [Fact]
    public void Header_LinksToTheProfileFavorites()
        => Assert.Contains("/account/profile#favorites", File.ReadAllText(Path.Combine(WebDir, "Pages", "Shared", "_Layout.cshtml")));

    [Fact]
    public void CommentsKeys_UsedByPageModels_Exist()
    {
        var keys = Resources();
        var files = new[]
        {
            Path.Combine("Pages", "Content", "Detail.cshtml.cs"),
            Path.Combine("Areas", "Admin", "Pages", "Comments", "Index.cshtml.cs"),
            Path.Combine("Areas", "Admin", "Pages", "Comments", "Reports.cshtml.cs"),
            Path.Combine("Areas", "Admin", "Pages", "Comments", "Words.cshtml.cs")
        };
        var used = files
            .SelectMany(f => Regex.Matches(File.ReadAllText(Path.Combine(WebDir, f)), "\"((?:Comments|Panel\\.Comments)\\.[A-Za-z.]+)\"").Select(m => m.Groups[1].Value))
            .Distinct()
            .ToList();

        Assert.Contains("Comments.Notice.Pending", used);
        Assert.Contains("Panel.Comments.Approved", used);
        foreach (var key in used) Assert.Contains(key, keys.Keys);
    }

    [Fact]
    public void EveryCommentsAdminPage_IsGuardedByTheModuleSwitch_AndThePermission()
    {
        var folder = Path.Combine(WebDir, "Areas", "Admin", "Pages", "Comments");
        var models = Directory.GetFiles(folder, "*.cshtml.cs");

        Assert.Equal(3, models.Length);
        foreach (var model in models)
        {
            var text = File.ReadAllText(model);
            Assert.Contains("[RequireFeature(FeatureKeys.Comments)]", text);
            Assert.Contains("[Authorize(Policy = PermissionKeys.Comments)]", text);
        }
    }

    [Fact]
    public void ContentPage_ChecksTheModuleSwitch_BeforeAcceptingComments()
    {
        var text = File.ReadAllText(Path.Combine(WebDir, "Pages", "Content", "Detail.cshtml.cs"));

        Assert.True(Regex.Matches(text, "features\\.IsEnabledAsync\\(FeatureKeys\\.Comments").Count >= 3);
    }

    [Fact]
    public void DownloadEndpoints_AreMappedInProgram()
        => Assert.Contains("MapDownloadEndpoints()", File.ReadAllText(Path.Combine(WebDir, "Program.cs")));

    [Fact]
    public void SourcesBoxTitle_IsTheSpecText()
        => Assert.Equal("منبع و مستندات معتبر", Resources()["Detail.Sources.Title"]);

    [Fact]
    public void PdfJs_IsServedFromTheSiteItself_NotFromACdn()
    {
        var lib = Path.Combine(WebDir, "wwwroot", "lib", "pdfjs");

        Assert.True(File.Exists(Path.Combine(lib, "pdf.min.js")));
        Assert.True(File.Exists(Path.Combine(lib, "pdf.worker.min.js")));
        Assert.True(File.Exists(Path.Combine(lib, "LICENSE")));

        var viewer = File.ReadAllText(Path.Combine(WebDir, "Pages", "Shared", "_ContentPlayer.cshtml"));
        Assert.DoesNotContain("http://", viewer);
        Assert.DoesNotContain("cdn", viewer, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/lib/pdfjs/pdf.min.js", viewer);
    }

    [Fact]
    public void StreamEndpoint_IsMappedInProgram()
        => Assert.Contains("MapStreamEndpoints()", File.ReadAllText(Path.Combine(WebDir, "Program.cs")));
}
