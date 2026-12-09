using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Home;
using MerajAndisheh.Infrastructure.StaticPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۸: صفحه‌های ثابت: مدیریت در پنل، پاک‌سازی متن و نمایش عمومی (/p/{slug} و فوتر).</summary>
public class StaticPageTests
{
    private const int Actor = 1;

    private static StaticPageAdminService Admin(AppDbContext db)
        => new(db, new GanssContentHtmlSanitizer(), NullLogger<StaticPageAdminService>.Instance);

    private static StaticPageSaveRequest Page(string? slug = "about", string? title = "درباره‌ی ما", string? body = "<p>متن</p>", bool footer = true, int? id = null)
        => new(id, slug, title, body, footer);

    [Fact]
    public async Task Create_CleansTheSlug_AndAppendsToTheEnd()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var admin = Admin(db);

        await admin.SaveAsync(Page(slug: "  About "), Actor);
        await admin.SaveAsync(Page(slug: "contact", title: "تماس"), Actor);

        var rows = await admin.ListAsync();
        Assert.Equal(new[] { "about", "contact" }, rows.Select(r => r.Slug).ToArray());
        Assert.Equal(new[] { 1, 2 }, rows.Select(r => r.SortOrder).ToArray());
    }

    [Fact]
    public async Task TheBody_IsSanitizedBeforeItIsSaved()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var admin = Admin(db);

        var id = (await admin.SaveAsync(Page(body: "<p onclick=\"x()\">سلام</p><script>alert(1)</script><iframe src=\"https://evil.example\"></iframe>"), Actor)).Id!.Value;

        var body = (await admin.GetAsync(id))!.Body;
        Assert.Contains("سلام", body);
        Assert.DoesNotContain("<script", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("alert(1)", body);
        Assert.DoesNotContain("onclick", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("iframe", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Validation_RejectsBadSlugsTitlesAndBodies()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var admin = Admin(db);

        Assert.Equal(HomeError.SlugRequired, (await admin.SaveAsync(Page(slug: "  "), Actor)).Error);
        Assert.Equal(HomeError.SlugInvalid, (await admin.SaveAsync(Page(slug: "a b"), Actor)).Error);
        Assert.Equal(HomeError.SlugInvalid, (await admin.SaveAsync(Page(slug: "درباره"), Actor)).Error);
        Assert.Equal(HomeError.TitleRequired, (await admin.SaveAsync(Page(title: " "), Actor)).Error);
        Assert.Equal(HomeError.TitleTooLong, (await admin.SaveAsync(Page(title: new string('ا', 201)), Actor)).Error);
        Assert.Equal(HomeError.BodyRequired, (await admin.SaveAsync(Page(body: "   "), Actor)).Error);
        Assert.Equal(HomeError.BodyRequired, (await admin.SaveAsync(Page(body: "<p></p><script>x</script>"), Actor)).Error);
        Assert.Equal(HomeError.BodyTooLong, (await admin.SaveAsync(Page(body: "<p>" + new string('ا', 50_000) + "</p>"), Actor)).Error);

        Assert.Empty(await db.StaticPages.ToListAsync());
    }

    [Fact]
    public async Task ASlugMustBeUnique_ButEditingKeepsItsOwn()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var admin = Admin(db);
        var about = (await admin.SaveAsync(Page(slug: "about"), Actor)).Id!.Value;
        var contact = (await admin.SaveAsync(Page(slug: "contact", title: "تماس"), Actor)).Id!.Value;

        Assert.Equal(HomeError.SlugDuplicate, (await admin.SaveAsync(Page(slug: "ABOUT", title: "تکراری"), Actor)).Error);
        Assert.Equal(HomeError.SlugDuplicate, (await admin.SaveAsync(Page(slug: "about", title: "تماس", id: contact), Actor)).Error);

        // ذخیره‌ی دوباره‌ی همان صفحه با همان نشانی مشکلی ندارد
        Assert.True((await admin.SaveAsync(Page(slug: "about", title: "درباره‌ی ما ۲", id: about), Actor)).Succeeded);
        Assert.Equal("درباره‌ی ما ۲", (await admin.GetAsync(about))!.Title);
        Assert.Equal(HomeError.NotFound, (await admin.SaveAsync(Page(slug: "x", id: 999), Actor)).Error);
    }

    [Fact]
    public async Task MoveAndDelete_Work()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var admin = Admin(db);
        var a = (await admin.SaveAsync(Page(slug: "a", title: "الف"), Actor)).Id!.Value;
        var b = (await admin.SaveAsync(Page(slug: "b", title: "ب"), Actor)).Id!.Value;

        await admin.MoveAsync(b, -1);
        Assert.Equal(new[] { "b", "a" }, (await admin.ListAsync()).Select(r => r.Slug).ToArray());
        Assert.True((await admin.MoveAsync(b, -1)).Succeeded);
        Assert.Equal(HomeError.NotFound, (await admin.MoveAsync(999, 1)).Error);

        Assert.True((await admin.DeleteAsync(a, Actor)).Succeeded);
        Assert.Equal(new[] { "b" }, (await admin.ListAsync()).Select(r => r.Slug).ToArray());
        Assert.Equal(HomeError.NotFound, (await admin.DeleteAsync(a, Actor)).Error);
    }

    [Fact]
    public async Task FooterLinks_AreThePagesWithShowInFooter_InOrder()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var admin = Admin(db);
        await admin.SaveAsync(Page(slug: "terms", title: "قوانین"), Actor);
        await admin.SaveAsync(Page(slug: "draft-page", title: "پنهان", footer: false), Actor);
        await admin.SaveAsync(Page(slug: "about", title: "درباره‌ی ما"), Actor);

        var links = await new StaticPageService(db).GetFooterLinksAsync();

        Assert.Equal(new[] { "terms", "about" }, links.Select(l => l.Slug).ToArray());
        Assert.Equal(new[] { "قوانین", "درباره‌ی ما" }, links.Select(l => l.Title).ToArray());
    }

    [Fact]
    public async Task GetBySlug_IsCaseInsensitive_AndNullForUnknownOrInvalidSlugs()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await Admin(db).SaveAsync(Page(slug: "about", body: "<p>متن درباره</p>"), Actor);
        var service = new StaticPageService(db);

        var page = await service.GetBySlugAsync("About");
        Assert.NotNull(page);
        Assert.Equal("درباره‌ی ما", page!.Title);
        Assert.Contains("متن درباره", page.Body);

        Assert.Null(await service.GetBySlugAsync("missing"));
        Assert.Null(await service.GetBySlugAsync("../secret"));
        Assert.Null(await service.GetBySlugAsync(null));
        Assert.Null(await service.GetBySlugAsync("  "));
    }
}
