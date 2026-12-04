using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Data.Seed;

/// <summary>
/// فقط برای توسعه (مرحله‌ی ۱۲): ساخت و پاک‌کردن محتوای نمونه‌ی منتشرشده برای تست کارایی و ظاهر بانک محتوا
/// (معیار «با ۱۰۰۰ محتوا زیر ۲ ثانیه»). همه‌ی نمونه‌ها slug با پیشوند «sample-» دارند؛ پس پاک‌کردن به محتوای واقعی دست نمی‌زند.
/// تکرارپذیر: اجرای دوباره فقط نمونه‌های کم‌بودنی را می‌سازد. در تولید فراخوانی نمی‌شود (DatabaseInitializer فقط در توسعه اجرا می‌شود).
/// </summary>
public static class SampleContentSeeder
{
    public const string SlugPrefix = "sample-";
    public const int DefaultCount = 1000;
    private const int BatchSize = 200;

    private static readonly string[] Subjects =
    [
        "تاریخ", "رسانه", "اقتصاد", "فرهنگ", "سواد رسانه‌ای", "دشمن‌شناسی", "جامعه", "علم", "هنر", "سیاست"
    ];

    private static readonly string[] Templates =
    [
        "مسیر {0}", "درآمدی بر {0}", "روایتی از {0}", "پرسش‌های {0}", "ریشه‌های {0}", "{0} در یک نگاه"
    ];

    private static readonly ContentFormat[] Formats = Enum.GetValues<ContentFormat>();

    public static Task<int> CountAsync(AppDbContext db, CancellationToken cancellationToken = default)
        => db.ContentItems.CountAsync(c => c.Slug.StartsWith(SlugPrefix), cancellationToken);

    /// <summary>محتوای نمونه را تا تعداد <paramref name="count"/> کامل می‌کند و تعداد ساخته‌شده‌ی جدید را برمی‌گرداند.</summary>
    public static async Task<int> SeedAsync(AppDbContext db, int creatorId, int count, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var existingSlugs = await db.ContentItems
            .Where(c => c.Slug.StartsWith(SlugPrefix))
            .Select(c => c.Slug)
            .ToListAsync(cancellationToken);
        var existing = existingSlugs.ToHashSet();

        var topicIds = await db.Topics.Where(t => t.IsActive).Select(t => t.Id).ToListAsync(cancellationToken);
        var ageGroupIds = await db.AgeGroups.Where(a => a.IsActive).Select(a => a.Id).ToListAsync(cancellationToken);
        var impactIds = await db.ImpactLevels.Select(i => i.Id).ToListAsync(cancellationToken);

        var random = new Random(12345);
        var created = 0;
        var batch = new List<ContentItem>(BatchSize);

        for (var i = 1; i <= count; i++)
        {
            var slug = $"{SlugPrefix}{i:D4}";
            // عددهای تصادفی همیشه مصرف می‌شوند تا نمونه‌ی شماره‌ی i در هر اجرا یکسان باشد
            var item = Build(i, slug, creatorId, utcNow, random, topicIds, ageGroupIds, impactIds);
            if (existing.Contains(slug)) continue;

            batch.Add(item);
            created++;

            if (batch.Count >= BatchSize)
            {
                await SaveBatchAsync(db, batch, cancellationToken);
            }
        }

        if (batch.Count > 0) await SaveBatchAsync(db, batch, cancellationToken);
        return created;
    }

    /// <summary>همه‌ی محتوای نمونه را پاک می‌کند و تعداد را برمی‌گرداند. محتوای واقعی (بدون پیشوند) دست‌نخورده می‌ماند.</summary>
    public static async Task<int> RemoveAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        var removed = 0;

        while (true)
        {
            var batch = await db.ContentItems
                .Where(c => c.Slug.StartsWith(SlugPrefix))
                .Include(c => c.Sources)
                .Include(c => c.Files)
                .Include(c => c.Topics)
                .Include(c => c.Tags)
                .Include(c => c.People)
                .Include(c => c.AgeGroups)
                .OrderBy(c => c.Id)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            if (batch.Count == 0) break;

            // مرحله‌ی ۱۳: بازدیدهای ثبت‌شده‌ی این محتواها (کلید خارجی Restrict) پیش از خود محتوا پاک می‌شوند
            var batchIds = batch.Select(c => c.Id).ToList();
            await db.ViewEvents.Where(e => batchIds.Contains(e.ContentId)).ExecuteDeleteAsync(cancellationToken);

            // مرحله‌ی ۱۴: دانلودهای ثبت‌شده‌ی این محتواها هم (کلید خارجی Restrict)
            await db.DownloadEvents.Where(e => batchIds.Contains(e.ContentId)).ExecuteDeleteAsync(cancellationToken);

            db.ContentItems.RemoveRange(batch);
            await db.SaveChangesAsync(cancellationToken);
            db.ChangeTracker.Clear();
            removed += batch.Count;
        }

        return removed;
    }

    private static async Task SaveBatchAsync(AppDbContext db, List<ContentItem> batch, CancellationToken cancellationToken)
    {
        db.ContentItems.AddRange(batch);
        await db.SaveChangesAsync(cancellationToken);
        db.ChangeTracker.Clear();
        batch.Clear();
    }

    private static ContentItem Build(
        int index,
        string slug,
        int creatorId,
        DateTime utcNow,
        Random random,
        IReadOnlyList<int> topicIds,
        IReadOnlyList<int> ageGroupIds,
        IReadOnlyList<int> impactIds)
    {
        var subject = Subjects[random.Next(Subjects.Length)];
        var template = Templates[random.Next(Templates.Length)];
        var title = $"{string.Format(template, subject)} ({index})";
        var summary = $"خلاصه‌ی آزمایشی برای «{title}». این محتوا فقط برای تست بانک محتوا ساخته شده است.";

        var item = new ContentItem
        {
            Title = title,
            Slug = slug,
            Summary = summary,
            Format = Formats[random.Next(Formats.Length)],
            Status = ContentStatus.Published,
            PublishedAt = utcNow.AddDays(-random.Next(0, 400)).AddMinutes(-random.Next(0, 1440)),
            ReadWatchMinutes = random.Next(3, 61),
            ViewCount = random.Next(0, 5001),
            LikeCount = random.Next(0, 501),
            LanguageCode = "fa",
            SearchText = SearchTextNormalizer.Build([title, summary]),
            ImpactLevelId = impactIds.Count > 0 && random.Next(4) > 0 ? impactIds[random.Next(impactIds.Count)] : null,
            CreatedById = creatorId,
            CreatedAt = utcNow,
            UpdatedAt = utcNow
        };

        item.Sources.Add(new ContentSource { Title = "منبع آزمایشی", SortOrder = 1 });

        // ۱ تا ۲ موضوع
        if (topicIds.Count > 0)
        {
            var first = topicIds[random.Next(topicIds.Count)];
            item.Topics.Add(new ContentTopic { TopicId = first });

            var second = topicIds[random.Next(topicIds.Count)];
            if (random.Next(3) == 0 && second != first) item.Topics.Add(new ContentTopic { TopicId = second });
        }

        // حدود ۴۰٪ بدون رده‌ی هدف (همه‌ی رده‌ها)؛ بقیه ۱ تا ۲ رده
        if (ageGroupIds.Count > 0 && random.Next(100) >= 40)
        {
            var first = ageGroupIds[random.Next(ageGroupIds.Count)];
            item.AgeGroups.Add(new ContentAgeGroup { AgeGroupId = first });

            var second = ageGroupIds[random.Next(ageGroupIds.Count)];
            if (random.Next(2) == 0 && second != first) item.AgeGroups.Add(new ContentAgeGroup { AgeGroupId = second });
        }

        return item;
    }
}
