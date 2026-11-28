using System.Xml.Linq;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>قاعده‌ی ثابت پروژه: همه‌ی متن‌های رابط از resx می‌آیند. برای هر کد خطا و هر دسته‌ی فایل باید متن فارسی باشد.</summary>
public class UploadResourceKeysTests
{
    private static HashSet<string> ResourceKeys()
    {
        var path = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Resources", "SharedResource.resx");
        return XDocument.Load(path).Descendants("data")
            .Select(d => d.Attribute("name")!.Value)
            .ToHashSet(StringComparer.Ordinal);
    }

    [Fact]
    public void EveryUploadError_HasAPersianMessage()
    {
        var keys = ResourceKeys();

        foreach (var error in Enum.GetValues<UploadError>())
        {
            Assert.Contains("Panel.Upload.Error." + error, keys);
        }
    }

    [Fact]
    public void EveryUploadCategory_HasAPersianName()
    {
        var keys = ResourceKeys();

        foreach (var category in Enum.GetValues<UploadCategory>())
        {
            Assert.Contains("Panel.Upload.Category." + category, keys);
        }
    }

    [Fact]
    public void UploadTestPage_UsesNoHardcodedPersianText()
    {
        var page = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Areas", "Admin", "Pages", "Dev", "Upload.cshtml");
        var text = File.ReadAllText(page);

        Assert.DoesNotContain(text, c => c is >= '\u0600' and <= '\u06FF');
    }
}
