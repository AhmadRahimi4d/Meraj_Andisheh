using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Dashboard;

/// <summary>
/// آمار پایه‌ی داشبورد (مرحله‌ی ۱۹). فقط بازدیدهای شمرده‌شده (IsCounted؛ قاعده‌ی ۳۰ دقیقه) حساب می‌شود.
/// بازدیدکننده‌ی یکتا: UserId اگر وارد شده باشد، وگرنه VisitorId. روز و هفته به وقت تهران است (هفته از شنبه).
/// جمع‌ها و فهرست‌های برتر در دیتابیس محاسبه می‌شود؛ جدول روزانه (حداکثر ۳۱ روز) و هفتگی (حداکثر ۱۲ هفته) از ردیف‌های
/// همان پنجره‌ی کوتاه در حافظه تجمیع می‌شود. تجمیع شبانه و نمودارها مرحله‌ی ۲۷ است.
/// </summary>
public sealed class DashboardService(AppDbContext db) : IDashboardService
{
    private const int TopCount = 10;

    public async Task<DashboardData> GetAsync(DashboardRange range, CancellationToken cancellationToken = default)
    {
        var views = db.ViewEvents.AsNoTracking().Where(v => v.IsCounted && v.OccurredAt < range.ToUtcExclusive);
        var downloads = db.DownloadEvents.AsNoTracking().Where(d => d.OccurredAt < range.ToUtcExclusive);

        if (range.FromUtc is DateTime from)
        {
            views = views.Where(v => v.OccurredAt >= from);
            downloads = downloads.Where(d => d.OccurredAt >= from);
        }

        var fileDownloads = downloads.Where(d => d.Kind == DownloadKind.File);

        // ---------- خلاصه
        var totalViews = await views.CountAsync(cancellationToken);
        var knownUsers = await views.Where(v => v.UserId != null).Select(v => v.UserId).Distinct().CountAsync(cancellationToken);
        var anonymousVisitors = await views.Where(v => v.UserId == null).Select(v => v.VisitorId).Distinct().CountAsync(cancellationToken);
        var uniqueVisitors = knownUsers + anonymousVisitors;

        var summary = new DashboardSummary(
            uniqueVisitors,
            totalViews,
            DashboardAggregation.AverageViews(totalViews, uniqueVisitors),
            await fileDownloads.CountAsync(cancellationToken),
            await downloads.CountAsync(d => d.Kind == DownloadKind.Story, cancellationToken));

        // ---------- جدول روزانه و هفتگی (فقط ردیف‌های پنجره‌ی کوتاه)
        var dayDates = DashboardRangeRules.DailyDates(range);
        var weekStarts = DashboardRangeRules.WeekStarts(range);

        var windowStartDate = dayDates.Concat(weekStarts).DefaultIfEmpty(range.ToDate).Min();
        var windowStartUtc = TehranCalendar.StartOfDayUtc(windowStartDate);

        var viewSamples = await views
            .Where(v => v.OccurredAt >= windowStartUtc)
            .Select(v => new ViewSample(v.OccurredAt, v.UserId, v.VisitorId))
            .ToListAsync(cancellationToken);

        var downloadTimes = await fileDownloads
            .Where(d => d.OccurredAt >= windowStartUtc)
            .Select(d => d.OccurredAt)
            .ToListAsync(cancellationToken);

        var days = DashboardAggregation.BuildDays(viewSamples, downloadTimes, dayDates);
        var weeks = DashboardAggregation.BuildWeeks(viewSamples, downloadTimes, weekStarts);

        // ---------- پربازدیدترین و پردانلودترین
        var topViewedCounts = await views
            .GroupBy(v => v.ContentId)
            .Select(g => new { ContentId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.ContentId)
            .Take(TopCount)
            .ToListAsync(cancellationToken);

        var topDownloadedCounts = await fileDownloads
            .GroupBy(d => d.ContentId)
            .Select(g => new { ContentId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.ContentId)
            .Take(TopCount)
            .ToListAsync(cancellationToken);

        var contentIds = topViewedCounts.Select(x => x.ContentId)
            .Concat(topDownloadedCounts.Select(x => x.ContentId))
            .Distinct()
            .ToList();

        Dictionary<int, (string Title, string? Slug)> contents = new();
        if (contentIds.Count > 0)
        {
            contents = await db.ContentItems
                .AsNoTracking()
                .Where(c => contentIds.Contains(c.Id))
                .Select(c => new { c.Id, c.Title, Slug = c.Status == ContentStatus.Published ? c.Slug : null })
                .ToDictionaryAsync(c => c.Id, c => (c.Title, c.Slug), cancellationToken);
        }

        return new DashboardData(
            range,
            summary,
            days,
            weeks,
            ToItems(topViewedCounts.Select(x => (x.ContentId, x.Count)), contents),
            ToItems(topDownloadedCounts.Select(x => (x.ContentId, x.Count)), contents));
    }

    private static List<DashboardTopItem> ToItems(
        IEnumerable<(int ContentId, int Count)> counts, IReadOnlyDictionary<int, (string Title, string? Slug)> contents)
        => counts
            .Where(x => contents.ContainsKey(x.ContentId))
            .Select(x => new DashboardTopItem(x.ContentId, contents[x.ContentId].Title, contents[x.ContentId].Slug, x.Count))
            .ToList();
}
