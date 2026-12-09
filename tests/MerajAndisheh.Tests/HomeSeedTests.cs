using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۸: داده‌ی اولیه‌ی قفسه‌ها و صفحه‌های ثابت.</summary>
public class HomeSeedTests
{
    [Fact]
    public async Task Seed_CreatesTheDefaultShelves_WithPersonalizedHidden()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();

        await DatabaseSeeder.SeedAsync(db);

        var shelves = await db.HomeShelves.AsNoTracking().OrderBy(s => s.SortOrder).ToListAsync();
        Assert.Equal(
            new[] { HomeShelfType.Personalized, HomeShelfType.Trending, HomeShelfType.Latest, HomeShelfType.Featured },
            shelves.Select(s => s.Type).ToArray());
        Assert.False(shelves[0].IsVisible);
        Assert.All(shelves.Skip(1), s => Assert.True(s.IsVisible));
        Assert.Equal(new[] { 1, 2, 3, 4 }, shelves.Select(s => s.SortOrder).ToArray());
    }

    [Fact]
    public async Task Seed_CreatesTheFourStaticPages_ForTheFooter()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();

        await DatabaseSeeder.SeedAsync(db);

        var pages = await db.StaticPages.AsNoTracking().OrderBy(p => p.SortOrder).ToListAsync();
        Assert.Equal(new[] { "about", "contact", "terms", "privacy" }, pages.Select(p => p.Slug).ToArray());
        Assert.All(pages, p =>
        {
            Assert.True(p.ShowInFooter);
            Assert.False(string.IsNullOrWhiteSpace(p.Title));
            Assert.False(string.IsNullOrWhiteSpace(p.Body));
        });
    }

    [Fact]
    public async Task Seed_RunTwice_CreatesNothingTwice()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();

        await DatabaseSeeder.SeedAsync(db);
        await DatabaseSeeder.SeedAsync(db);

        Assert.Equal(4, await db.HomeShelves.CountAsync());
        Assert.Equal(4, await db.StaticPages.CountAsync());
    }

    [Fact]
    public async Task Seed_DoesNotBringBackAShelfOrPageThatWasDeleted()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await DatabaseSeeder.SeedAsync(db);

        db.HomeShelves.Remove(await db.HomeShelves.FirstAsync(s => s.Type == HomeShelfType.Featured));
        db.StaticPages.Remove(await db.StaticPages.FirstAsync(p => p.Slug == "contact"));
        await db.SaveChangesAsync();

        await DatabaseSeeder.SeedAsync(db);

        Assert.Equal(3, await db.HomeShelves.CountAsync());
        Assert.Equal(3, await db.StaticPages.CountAsync());
    }

    [Fact]
    public async Task ThePrivacyPage_CarriesATeamNoteAboutLegalReview()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await DatabaseSeeder.SeedAsync(db);

        var privacy = await db.StaticPages.AsNoTracking().SingleAsync(p => p.Slug == "privacy");

        Assert.Contains("یادداشت برای تیم", privacy.Body);
    }
}
