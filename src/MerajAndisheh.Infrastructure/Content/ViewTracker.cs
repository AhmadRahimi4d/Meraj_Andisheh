using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>
/// ثبت بازدید (بخش ۳.۹): همه‌ی بازدیدهای غیرربات ViewEvent می‌شوند؛ فقط بازدید «شمرده‌شده» (قاعده‌ی ۳۰ دقیقه
/// از آخرین بازدید شمرده‌شده) ViewCount را زیاد می‌کند. بازدیدکننده با VisitorId کوکی شناخته می‌شود؛
/// اگر کاربر واردشده باشد، بازدیدهای قبلیِ همان حساب (از مرورگر دیگر) هم در پنجره حساب می‌شوند.
/// افزایش ViewCount یک UPDATE اتمیک است (ViewCount = ViewCount + 1) و از روی مقدار خوانده‌شده نوشته نمی‌شود.
/// </summary>
public sealed class ViewTracker(AppDbContext db, IClock clock) : IViewTracker
{
    public async Task<ViewTrackOutcome> TrackAsync(ViewTrackRequest request, CancellationToken cancellationToken = default)
    {
        if (BotUserAgentRules.IsBot(request.UserAgent)) return ViewTrackOutcome.IgnoredBot;

        var now = clock.UtcNow;
        var contentId = request.ContentId;
        var visitorId = request.VisitorId;
        var userId = request.UserId;

        var lastCountedAt = await db.ViewEvents
            .AsNoTracking()
            .Where(e => e.ContentId == contentId
                        && e.IsCounted
                        && (e.VisitorId == visitorId || (userId.HasValue && e.UserId == userId)))
            .OrderByDescending(e => e.OccurredAt)
            .Select(e => (DateTime?)e.OccurredAt)
            .FirstOrDefaultAsync(cancellationToken);

        var counted = ViewCountingRules.ShouldCount(lastCountedAt, now);

        db.ViewEvents.Add(new ViewEvent
        {
            ContentId = contentId,
            UserId = userId,
            VisitorId = visitorId,
            AgeGroupId = request.AgeGroupId,
            PrimaryTopicId = request.PrimaryTopicId,
            OccurredAt = now,
            IsCounted = counted
        });
        await db.SaveChangesAsync(cancellationToken);

        if (counted)
        {
            await db.ContentItems
                .Where(c => c.Id == contentId)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.ViewCount, c => c.ViewCount + 1), cancellationToken);
        }

        return counted ? ViewTrackOutcome.Counted : ViewTrackOutcome.RecordedNotCounted;
    }
}
