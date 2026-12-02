using System.Text.RegularExpressions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۲: بررسی فایل‌های بانک محتوا (کلیدهای resx، نبودن متن ثابت فارسی، اتصال Layout).</summary>
public class ContentBrowseFilesTests
{
    private static string WebDir() => Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web");

    private static readonly string[] BrowseViews =
    [
        Path.Combine("Pages", "Content", "Index.cshtml"),
        Path.Combine("Pages", "Search", "Index.cshtml"),
        Path.Combine("Pages", "Shared", "_ContentBrowser.cshtml"),
        Path.Combine("Pages", "Shared", "_ContentFilters.cshtml"),
        Path.Combine("Pages", "Shared", "_TopicTreeNode.cshtml"),
        Path.Combine("Pages", "Shared", "_ContentCard.cshtml"),
        Path.Combine("Pages", "Shared", "_Pager.cshtml"),
        Path.Combine("Pages", "Shared", "_MegaMenu.cshtml"),
    ];

    [Fact]
    public void AllBrowseFiles_Exist()
    {
        foreach (var view in BrowseViews)
            Assert.True(File.Exists(Path.Combine(WebDir(), view)), view);

        Assert.True(File.Exists(Path.Combine(WebDir(), "wwwroot", "css", "browse.css")));
        Assert.True(File.Exists(Path.Combine(WebDir(), "wwwroot", "js", "search.js")));
        Assert.True(File.Exists(Path.Combine(WebDir(), "wwwroot", "js", "filters.js")));
    }

    [Fact]
    public void EveryLiteralResourceKeyUsedByTheViews_ExistsInTheResxFile()
    {
        var resx = File.ReadAllText(Path.Combine(WebDir(), "Resources", "SharedResource.resx"));
        var views = BrowseViews.Append(Path.Combine("Pages", "Shared", "_Layout.cshtml"));

        foreach (var view in views)
        {
            var text = File.ReadAllText(Path.Combine(WebDir(), view));
            foreach (Match match in Regex.Matches(text, "L\\[\"([^\"]+)\""))
            {
                var key = match.Groups[1].Value;
                if (key.EndsWith('.')) continue; // کلید ساخته‌شده مثل L["Format." + قالب]؛ کلیدهای Format.* جدا بررسی می‌شوند

                Assert.True(resx.Contains($"name=\"{key}\""), $"{view}: missing resource key {key}");
            }
        }
    }

    [Fact]
    public void EveryContentFormat_HasAResourceKey()
    {
        var resx = File.ReadAllText(Path.Combine(WebDir(), "Resources", "SharedResource.resx"));

        foreach (var name in Enum.GetNames<MerajAndisheh.Core.Domain.Enums.ContentFormat>())
            Assert.True(resx.Contains($"name=\"Format.{name}\""), $"Format.{name}");
    }

    [Fact]
    public void TitleKeysOfThePages_ExistInTheResxFile()
    {
        var resx = File.ReadAllText(Path.Combine(WebDir(), "Resources", "SharedResource.resx"));

        Assert.Contains("name=\"Browse.Title\"", resx);
        Assert.Contains("name=\"Browse.SearchTitle\"", resx);
    }

    [Fact]
    public void BrowseViews_HaveNoHardcodedPersianInMarkup()
    {
        foreach (var view in BrowseViews)
        {
            var text = File.ReadAllText(Path.Combine(WebDir(), view));
            var withoutComments = Regex.Replace(text, @"@\*.*?\*@", string.Empty, RegexOptions.Singleline);

            Assert.DoesNotContain(withoutComments, c => c is >= '\u0600' and <= '\u06FF');
        }
    }

    [Fact]
    public void Layout_UsesTheTopicMegaMenu_TheSuggestScript_AndTheBrowseStyles()
    {
        var layout = File.ReadAllText(Path.Combine(WebDir(), "Pages", "Shared", "_Layout.cshtml"));

        Assert.Contains("_MegaMenu", layout);
        Assert.Contains("search.js", layout);
        Assert.Contains("browse.css", layout);
        Assert.Contains("/api/suggest", layout);
        Assert.Contains("asp-page=\"/Content/Index\"", layout);
    }

    [Fact]
    public void Scripts_DoNotLoadAnythingFromOutsideTheSite()
    {
        foreach (var script in new[] { "search.js", "filters.js" })
        {
            var text = File.ReadAllText(Path.Combine(WebDir(), "wwwroot", "js", script));

            Assert.DoesNotContain("http://", text);
            Assert.DoesNotContain("https://", text);
        }
    }

    [Fact]
    public void Program_MapsTheSuggestEndpoint()
    {
        var program = File.ReadAllText(Path.Combine(WebDir(), "Program.cs"));

        Assert.Contains("MapSuggestEndpoints", program);
    }
}
