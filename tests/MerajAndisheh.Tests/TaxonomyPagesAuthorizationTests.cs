using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>
/// معیار مرحله‌ی ۸: همکار بدون taxonomy.manage به هیچ‌یک از صفحه‌های طبقه‌بندی دسترسی ندارد.
/// هر صفحه‌ی این بخش باید با Policy همان کلید محافظت شود.
/// </summary>
public class TaxonomyPagesAuthorizationTests
{
    private static string PagesFolder()
        => Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Areas", "Admin", "Pages", "Taxonomy");

    [Fact]
    public void EveryTaxonomyPage_IsProtectedByTheTaxonomyPolicy()
    {
        var files = Directory.GetFiles(PagesFolder(), "*.cshtml.cs", SearchOption.AllDirectories);

        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            Assert.True(text.Contains("[Authorize(Policy = PermissionKeys.Taxonomy)]"),
                $"{Path.GetFileName(Path.GetDirectoryName(file))}/{Path.GetFileName(file)} has no taxonomy policy");
        }
    }

    [Fact]
    public void ThereIsAPagePerSection()
    {
        var expected = new[] { "Topics", "Tags", "People", "ImpactLevels", "AgeGroups" };

        foreach (var section in expected)
        {
            Assert.True(File.Exists(Path.Combine(PagesFolder(), section, "Index.cshtml.cs")), section);
        }
    }
}
