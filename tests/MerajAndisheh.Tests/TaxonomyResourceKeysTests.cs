using System.Xml.Linq;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>قاعده‌ی ثابت پروژه: همه‌ی متن‌های رابط از resx می‌آیند (مرحله‌ی ۸).</summary>
public class TaxonomyResourceKeysTests
{
    private static HashSet<string> ResourceKeys()
    {
        var path = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Resources", "SharedResource.resx");
        return XDocument.Load(path).Descendants("data")
            .Select(d => d.Attribute("name")!.Value)
            .ToHashSet(StringComparer.Ordinal);
    }

    [Fact]
    public void EveryTaxonomyError_HasAPersianMessage()
    {
        var keys = ResourceKeys();

        foreach (var error in Enum.GetValues<TaxonomyError>())
        {
            Assert.Contains("Panel.Taxonomy.Error." + error, keys);
        }
    }

    [Fact]
    public void EveryTheme_HasAPersianName()
    {
        var keys = ResourceKeys();

        foreach (var theme in ThemeCatalog.All)
        {
            Assert.Contains("Panel.Taxonomy.Theme." + theme, keys);
        }
    }

    [Fact]
    public void MenuLabel_Exists()
    {
        var keys = ResourceKeys();

        foreach (var item in AdminMenuCatalog.Items)
        {
            Assert.Contains(item.LabelKey, keys);
        }
    }

    [Fact]
    public void TaxonomyPages_UseNoHardcodedPersianText()
    {
        var folder = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Areas", "Admin", "Pages", "Taxonomy");
        var files = Directory.GetFiles(folder, "*.cshtml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Areas", "Admin", "Pages", "Shared"), "_TaxonomyNav.cshtml"))
            .ToList();

        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain(text, c => c is >= '\u0600' and <= '\u06FF');
        }
    }
}
