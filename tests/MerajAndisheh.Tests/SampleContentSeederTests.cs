using System.Diagnostics;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Data.Seed;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۲: محتوای نمونه‌ی فقط-توسعه و معیار «با ۱۰۰۰ محتوا زیر ۲ ثانیه».</summary>
public class SampleContentSeederTests
{
    private static async Task<(AppDbContext Db, int CreatorId)> PrepareAsync(SqliteTestDatabase database)
    {
        var db = database.CreateContext();
        await DatabaseSeeder.SeedAsync(db);
        var creatorId = await TaxonomyTestData.AddCreatorAsync(db);
        return (db, creatorId);
    }

    [Fact]
    public async Task Seed_CreatesPublishedSampleContent_WithPrefixedSlugs()
    {
        using var database = new SqliteTestDatabase();
        var (db, creatorId) = await PrepareAsync(database);
        await using var _ = db;

        var created = await SampleContentSeeder.SeedAsync(db, creatorId, 50, BrowseTestData.Now);

        Assert.Equal(50, created);
        Assert.Equal(50, await SampleContentSeeder.CountAsync(db));
        Assert.True(await db.ContentItems.AllAsync(c => c.Slug.StartsWith(SampleContentSeeder.SlugPrefix) && c.Status == ContentStatus.Published));
        Assert.True(await db.ContentItems.AllAsync(c => c.Sources.Any() && c.Topics.Any()));
    }

    [Fact]
    public async Task Seed_IsRepeatable_AndOnlyFillsWhatIsMissing()
    {
        using var database = new SqliteTestDatabase();
        var (db, creatorId) = await PrepareAsync(database);
        await using var _ = db;

        await SampleContentSeeder.SeedAsync(db, creatorId, 30, BrowseTestData.Now);
        var again = await SampleContentSeeder.SeedAsync(db, creatorId, 30, BrowseTestData.Now);
        var more = await SampleContentSeeder.SeedAsync(db, creatorId, 40, BrowseTestData.Now);

        Assert.Equal(0, again);
        Assert.Equal(10, more);
        Assert.Equal(40, await SampleContentSeeder.CountAsync(db));
    }

    [Fact]
    public async Task Remove_DeletesOnlySamples_AndKeepsRealContent()
    {
        using var database = new SqliteTestDatabase();
        var (db, creatorId) = await PrepareAsync(database);
        await using var _ = db;

        await BrowseTestData.AddContentAsync(db, creatorId, "real-content", "محتوای واقعی", ContentFormat.Article, BrowseTestData.Now);
        await SampleContentSeeder.SeedAsync(db, creatorId, 450, BrowseTestData.Now);

        var removed = await SampleContentSeeder.RemoveAsync(db);

        Assert.Equal(450, removed);
        Assert.Equal(0, await SampleContentSeeder.CountAsync(db));
        Assert.Equal(1, await db.ContentItems.CountAsync());
        Assert.Equal(0, await db.ContentSources.CountAsync(s => s.Title == "منبع آزمایشی"));
    }

    [Fact]
    public async Task BrowsingPage_With1000Items_RespondsInUnderTwoSeconds()
    {
        using var database = new SqliteTestDatabase();
        var (db, creatorId) = await PrepareAsync(database);
        await using var _ = db;

        await SampleContentSeeder.SeedAsync(db, creatorId, SampleContentSeeder.DefaultCount, BrowseTestData.Now);

        var tree = await BrowseTestData.LoadTreeAsync(db);
        var ages = await BrowseTestData.LoadAgeGroupsAsync(db);
        var service = new ContentSearchService(db);

        var watch = Stopwatch.StartNew();
        var firstPage = await service.SearchAsync(ContentSearchCriteria.Empty, ages["adult"], tree);
        var searched = await service.SearchAsync(ContentSearchCriteria.Empty with { Query = "مسیر تاریخ" }, ages["teen"], tree);
        var childPage = await service.SearchAsync(ContentSearchCriteria.Empty with { Sort = ContentSortOrder.MostViewed }, ages["child"], tree);
        watch.Stop();

        Assert.Equal(SampleContentSeeder.DefaultCount, firstPage.TotalCount);
        Assert.Equal(ContentSearchLimits.PageSize, firstPage.Items.Count);
        Assert.True(searched.TotalCount >= 0);
        Assert.True(childPage.TotalCount < SampleContentSeeder.DefaultCount); // کودک بخشی از محتوا را نمی‌بیند
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"Three queries took {watch.Elapsed.TotalMilliseconds:F0} ms");
    }
}
