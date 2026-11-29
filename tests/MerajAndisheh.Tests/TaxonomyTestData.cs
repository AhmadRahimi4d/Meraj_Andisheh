using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Data.Seed;
using MerajAndisheh.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Tests;

/// <summary>داده‌ی کمکی تست‌های مدیریت طبقه‌بندی (مرحله‌ی ۸) روی SQLite درون‌حافظه.</summary>
public static class TaxonomyTestData
{
    private static readonly DateTime Now = new(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>چهار رده‌ی سنی پیش‌فرض (همان Seed برنامه).</summary>
    public static async Task SeedAgeGroupsAsync(AppDbContext db)
    {
        foreach (var seed in SeedData.AgeGroups)
        {
            db.AgeGroups.Add(new AgeGroup
            {
                Key = seed.Key,
                Name = seed.Name,
                MinAge = seed.MinAge,
                MaxAge = seed.MaxAge,
                ThemeKey = seed.ThemeKey,
                SortOrder = seed.SortOrder,
                IsActive = true
            });
        }

        await db.SaveChangesAsync();
    }

    /// <summary>یک کاربر سازنده (ContentItem.CreatedById کلید خارجی به جدول کاربران دارد).</summary>
    public static async Task<int> AddCreatorAsync(AppDbContext db)
    {
        var user = new AppUser
        {
            UserName = "creator@example.com",
            NormalizedUserName = "CREATOR@EXAMPLE.COM",
            DisplayName = "سازنده",
            CreatedAt = Now
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    /// <summary>یک محتوای ساده (پیش‌نویس). برای تست «حذف موضوع/برچسب/شخصیت/سطحِ دارای محتوا رد می‌شود».</summary>
    public static async Task<ContentItem> AddContentAsync(AppDbContext db, int creatorId, string slug = "content-1", int? impactLevelId = null)
    {
        var content = new ContentItem
        {
            Title = "محتوای آزمایشی",
            Slug = slug,
            Summary = "خلاصه",
            Format = ContentFormat.Article,
            Status = ContentStatus.Draft,
            ImpactLevelId = impactLevelId,
            SearchText = "محتوای آزمایشی",
            CreatedById = creatorId,
            CreatedAt = Now,
            UpdatedAt = Now
        };

        db.ContentItems.Add(content);
        await db.SaveChangesAsync();
        return content;
    }
}
