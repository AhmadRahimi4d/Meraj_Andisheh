using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data.Seed;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Data;

/// <summary>
/// داده‌ی اولیه. تکرارپذیر است: اجرای چندباره چیزی تکراری نمی‌سازد و ویرایش‌های مدیر را رونویسی نمی‌کند.
/// - رده‌ی سنی، کلید ماژول، تنظیمات: بر اساس کلید، فقط موارد ناموجود اضافه می‌شوند.
/// - سطح اثرگذاری و موضوعات: فقط وقتی جدول کاملاً خالی است (اولین اجرا).
/// </summary>
public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        await SeedAgeGroupsAsync(db, cancellationToken);
        await SeedImpactLevelsAsync(db, cancellationToken);
        await SeedTopicsAsync(db, cancellationToken);
        await SeedFeatureFlagsAsync(db, cancellationToken);
        await SeedSiteSettingsAsync(db, cancellationToken);
        await SeedHomeShelvesAsync(db, cancellationToken);
        await SeedStaticPagesAsync(db, cancellationToken);
        await MoveLegacySlideAgeGroupsAsync(db, cancellationToken);
    }

    /// <summary>
    /// انتقال یک‌باره: اسلایدی که از نسخه‌ی تک‌رده‌ای مانده (ستون قدیمی AgeGroupId) رده‌اش را به جدول چندرده‌ای می‌برد
    /// و ستون قدیمی را خالی می‌کند. اجرای دوباره چیزی تغییر نمی‌دهد.
    /// </summary>
    private static async Task MoveLegacySlideAgeGroupsAsync(AppDbContext db, CancellationToken ct)
    {
        var legacy = await db.HeroSlides.Where(s => s.AgeGroupId != null).ToListAsync(ct);
        if (legacy.Count == 0) return;

        foreach (var slide in legacy)
        {
            var groupId = slide.AgeGroupId!.Value;
            var exists = await db.HeroSlideAgeGroups.AnyAsync(g => g.HeroSlideId == slide.Id && g.AgeGroupId == groupId, ct);
            if (!exists) db.HeroSlideAgeGroups.Add(new HeroSlideAgeGroup { HeroSlideId = slide.Id, AgeGroupId = groupId });

            slide.AgeGroupId = null;
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>قفسه‌های اولیه‌ی صفحه‌ی اصلی؛ فقط وقتی جدول کاملاً خالی است (قفسه‌ای که مدیر حذف کرده برنمی‌گردد).</summary>
    private static async Task SeedHomeShelvesAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.HomeShelves.AnyAsync(ct)) return;

        var order = 1;
        foreach (var seed in SeedData.HomeShelves)
        {
            db.HomeShelves.Add(new HomeShelf { Title = seed.Title, Type = seed.Type, IsVisible = seed.IsVisible, SortOrder = order++ });
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>متن اولیه‌ی صفحه‌های ثابت؛ فقط وقتی جدول کاملاً خالی است.</summary>
    private static async Task SeedStaticPagesAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.StaticPages.AnyAsync(ct)) return;

        var order = 1;
        foreach (var seed in SeedData.StaticPages)
        {
            db.StaticPages.Add(new StaticPage
            {
                Slug = seed.Slug,
                Title = seed.Title,
                Body = seed.Body,
                ShowInFooter = seed.ShowInFooter,
                SortOrder = order++
            });
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedAgeGroupsAsync(AppDbContext db, CancellationToken ct)
    {
        var existing = await db.AgeGroups.Select(a => a.Key).ToListAsync(ct);

        foreach (var seed in SeedData.AgeGroups.Where(s => !existing.Contains(s.Key)))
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

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedImpactLevelsAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.ImpactLevels.AnyAsync(ct)) return;

        var order = 1;
        foreach (var name in SeedData.ImpactLevels)
        {
            db.ImpactLevels.Add(new ImpactLevel { Name = name, SortOrder = order++ });
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedTopicsAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.Topics.AnyAsync(ct)) return;

        var usedSlugs = new List<string>();
        var rootOrder = 1;

        foreach (var rootSeed in SeedData.Topics)
        {
            var root = new Topic
            {
                Name = rootSeed.Name,
                Slug = NextSlug(rootSeed.Name, usedSlugs),
                SortOrder = rootOrder++,
                IsActive = true
            };

            var childOrder = 1;
            foreach (var childName in rootSeed.Children)
            {
                root.Children.Add(new Topic
                {
                    Name = childName,
                    Slug = NextSlug(childName, usedSlugs),
                    SortOrder = childOrder++,
                    IsActive = true
                });
            }

            db.Topics.Add(root); // فرزندان همراه والد (با کلید خارجی درست) ذخیره می‌شوند
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedFeatureFlagsAsync(AppDbContext db, CancellationToken ct)
    {
        var existing = await db.FeatureFlags.Select(f => f.Key).ToListAsync(ct);

        // همه‌ی ماژول‌های اختیاری در ابتدا خاموش‌اند؛ مرحله‌ی هر ماژول کلید خودش را روشن می‌کند.
        foreach (var key in FeatureKeys.All.Where(k => !existing.Contains(k)))
        {
            db.FeatureFlags.Add(new FeatureFlag { Key = key, IsEnabled = false });
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedSiteSettingsAsync(AppDbContext db, CancellationToken ct)
    {
        var existing = await db.SiteSettings.Select(s => s.Key).ToListAsync(ct);

        foreach (var (key, value) in SeedData.SiteSettings.Where(kv => !existing.Contains(kv.Key)))
        {
            db.SiteSettings.Add(new SiteSetting { Key = key, Value = value });
        }

        await db.SaveChangesAsync(ct);
    }

    private static string NextSlug(string name, List<string> usedSlugs)
    {
        var slug = SlugGenerator.Generate(name, usedSlugs);
        usedSlugs.Add(slug);
        return slug;
    }
}
