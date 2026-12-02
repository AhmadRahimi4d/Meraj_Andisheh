using System.Text.RegularExpressions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۱: بررسی فایل‌های دروازه‌ی سن (کلیدهای resx، نبودن متن ثابت فارسی در Viewها).</summary>
public class AgeGateFilesTests
{
    private static string WebDir() => Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web");

    private static readonly string[] Views =
    [
        Path.Combine("Pages", "Shared", "_AgeGate.cshtml"),
        Path.Combine("Pages", "Shared", "_AgeSwitch.cshtml"),
        Path.Combine("Pages", "Shared", "_Layout.cshtml"),
    ];

    [Fact]
    public void EveryResourceKeyUsedByTheAgeViews_ExistsInTheResxFile()
    {
        var resx = File.ReadAllText(Path.Combine(WebDir(), "Resources", "SharedResource.resx"));

        foreach (var view in Views)
        {
            var text = File.ReadAllText(Path.Combine(WebDir(), view));
            foreach (Match match in Regex.Matches(text, "L\\[\"([^\"]+)\""))
            {
                var key = match.Groups[1].Value;
                Assert.True(resx.Contains($"name=\"{key}\""), $"{view}: missing resource key {key}");
            }
        }
    }

    [Fact]
    public void AgeViews_HaveNoHardcodedPersianInMarkup()
    {
        foreach (var view in Views.Take(2))
        {
            var text = File.ReadAllText(Path.Combine(WebDir(), view));

            // کامنت‌های Razor حذف می‌شوند؛ باقی‌مانده نباید حرف فارسی داشته باشد
            var withoutComments = Regex.Replace(text, @"@\*.*?\*@", string.Empty, RegexOptions.Singleline);
            Assert.DoesNotContain(withoutComments, c => c is >= '\u0600' and <= '\u06FF');
        }
    }

    [Fact]
    public void AgeGateFiles_ExistAndLayoutUsesThem()
    {
        var layout = File.ReadAllText(Path.Combine(WebDir(), "Pages", "Shared", "_Layout.cshtml"));

        Assert.Contains("_AgeGate", layout);
        Assert.Contains("_AgeSwitch", layout);
        Assert.Contains("agegate.css", layout);
        Assert.Contains("age.js", layout);
        Assert.True(File.Exists(Path.Combine(WebDir(), "wwwroot", "css", "agegate.css")));
        Assert.True(File.Exists(Path.Combine(WebDir(), "wwwroot", "js", "age.js")));
    }
}
