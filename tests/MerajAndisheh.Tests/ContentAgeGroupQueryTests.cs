using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۱: مثال A/B/C بخش ۳.۲ روی دیتابیس (Query آماده‌ی مرحله‌ی ۱۲).</summary>
public class ContentAgeGroupQueryTests
{
    private static readonly DateTime Now = new(2026, 12, 2, 8, 0, 0, DateTimeKind.Utc);

    private static async Task<ContentItem> AddAsync(AppDbContext db, int creatorId, string slug, DateTime publishedAt, params int[] targetIds)
    {
        var content = new ContentItem
        {
            Title = slug,
            Slug = slug,
            Summary = "خلاصه",
            Format = ContentFormat.Article,
            Status = ContentStatus.Published,
            PublishedAt = publishedAt,
            SearchText = slug,
            CreatedById = creatorId,
            CreatedAt = Now,
            UpdatedAt = Now,
            AgeGroups = targetIds.Select(id => new ContentAgeGroup { AgeGroupId = id }).ToList()
        };

        db.ContentItems.Add(content);
        await db.SaveChangesAsync();
        return content;
    }

    private static async Task<(AppDbContext Db, Dictionary<string, AgeGroupOption> Groups)> ArrangeAsync(SqliteTestDatabase database)
    {
        var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var creator = await TaxonomyTestData.AddCreatorAsync(db);

        var groups = (await db.AgeGroups.AsNoTracking().ToListAsync())
            .ToDictionary(a => a.Key, a => new AgeGroupOption(a.Id, a.Key, a.Name, a.MinAge, a.MaxAge, a.ThemeKey, a.SortOrder));

        // A (نوجوان و جوان) قدیمی‌ترین، C (بدون هدف) میانی، B (بزرگسال) جدیدترین
        await AddAsync(db, creator, "A", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), groups["teen"].Id, groups["youth"].Id);
        await AddAsync(db, creator, "B", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc), groups["adult"].Id);
        await AddAsync(db, creator, "C", new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));

        return (db, groups);
    }

    private static async Task<string> OrderFor(AppDbContext db, AgeGroupOption group)
    {
        var slugs = await db.ContentItems.AsNoTracking().ForAgeGroup(group).Select(c => c.Slug).ToListAsync();
        return string.Join("", slugs);
    }

    [Fact]
    public async Task Child_SeesOnlyC()
    {
        using var database = new SqliteTestDatabase();
        var (db, groups) = await ArrangeAsync(database);
        await using var _ = db;

        Assert.Equal("C", await OrderFor(db, groups["child"]));
    }

    [Fact]
    public async Task Teen_OrderIs_A_C_B()
    {
        using var database = new SqliteTestDatabase();
        var (db, groups) = await ArrangeAsync(database);
        await using var _ = db;

        Assert.Equal("ACB", await OrderFor(db, groups["teen"]));
    }

    [Fact]
    public async Task Adult_OrderIs_B_C_A()
    {
        using var database = new SqliteTestDatabase();
        var (db, groups) = await ArrangeAsync(database);
        await using var _ = db;

        Assert.Equal("BCA", await OrderFor(db, groups["adult"]));
    }

    [Fact]
    public async Task VisibleForAgeGroup_DoesNotFilterForNonChildGroups()
    {
        using var database = new SqliteTestDatabase();
        var (db, groups) = await ArrangeAsync(database);
        await using var _ = db;

        Assert.Equal(3, await db.ContentItems.VisibleForAgeGroup(groups["youth"]).CountAsync());
        Assert.Equal(1, await db.ContentItems.VisibleForAgeGroup(groups["child"]).CountAsync());
    }
}
