using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>همکار بدون content.manage به هیچ‌یک از صفحه‌های مدیریت محتوا دسترسی ندارد.</summary>
public class ContentPagesAuthorizationTests
{
    [Fact]
    public void EveryContentPage_IsProtectedByTheContentPolicy()
    {
        var folder = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Areas", "Admin", "Pages", "Content");
        var files = Directory.GetFiles(folder, "*.cshtml.cs", SearchOption.AllDirectories);

        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            Assert.True(text.Contains("[Authorize(Policy = PermissionKeys.Content)]"), $"{Path.GetFileName(file)} has no content policy");
        }
    }
}
