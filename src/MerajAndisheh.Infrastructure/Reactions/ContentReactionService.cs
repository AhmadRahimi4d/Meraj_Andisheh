using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Reactions;

/// <summary>
/// لایک و علاقه‌مندی (مرحله‌ی ۱۵). تغییر وضعیت با «اول حذف»: اگر یک ردیف حذف شد یعنی روشن بود و حالا خاموش است؛
/// وگرنه اضافه می‌شود. کلید ترکیبی از لایک تکراری جلوگیری می‌کند و دوبار کلیک هم‌زمان خطا نمی‌دهد.
/// شمارنده‌ی LikeCount بعد از هر تغییر از روی خود جدول لایک‌ها دوباره حساب می‌شود (خودترمیم؛ با خطای احتمالی جمع نمی‌شود).
/// </summary>
public sealed class ContentReactionService(AppDbContext db, IClock clock) : IContentReactionService
{
    public async Task<ReactionState> GetStateAsync(int? userId, int contentId, CancellationToken cancellationToken = default)
    {
        var likeCount = await db.ContentItems
            .AsNoTracking()
            .Where(c => c.Id == contentId)
            .Select(c => c.LikeCount)
            .FirstOrDefaultAsync(cancellationToken);

        if (userId is null) return new ReactionState(false, false, likeCount);

        var uid = userId.Value;
        var liked = await db.Likes.AsNoTracking().AnyAsync(l => l.UserId == uid && l.ContentId == contentId, cancellationToken);
        var bookmarked = await db.Bookmarks.AsNoTracking().AnyAsync(b => b.UserId == uid && b.ContentId == contentId, cancellationToken);

        return new ReactionState(liked, bookmarked, likeCount);
    }

    public async Task<LikeToggleResult?> ToggleLikeAsync(int userId, string slug, AgeGroupOption ageGroup, CancellationToken cancellationToken = default)
    {
        var contentId = await FindVisibleContentIdAsync(slug, ageGroup, cancellationToken);
        if (contentId is null) return null;

        var id = contentId.Value;
        var removed = await db.Likes
            .Where(l => l.UserId == userId && l.ContentId == id)
            .ExecuteDeleteAsync(cancellationToken);

        var isOn = removed == 0;
        if (isOn)
        {
            var like = new Like { UserId = userId, ContentId = id, CreatedAt = clock.UtcNow };
            db.Likes.Add(like);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // کلیک هم‌زمان: همین لایک لحظه‌ای پیش ثبت شده است؛ نتیجه همان «روشن» است
                db.Entry(like).State = EntityState.Detached;
            }
        }

        var count = await db.Likes.CountAsync(l => l.ContentId == id, cancellationToken);
        await db.ContentItems
            .Where(c => c.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.LikeCount, count), cancellationToken);

        return new LikeToggleResult(isOn, count);
    }

    public async Task<bool?> ToggleBookmarkAsync(int userId, string slug, AgeGroupOption ageGroup, CancellationToken cancellationToken = default)
    {
        var contentId = await FindVisibleContentIdAsync(slug, ageGroup, cancellationToken);
        if (contentId is null) return null;

        var id = contentId.Value;
        var removed = await db.Bookmarks
            .Where(b => b.UserId == userId && b.ContentId == id)
            .ExecuteDeleteAsync(cancellationToken);

        if (removed > 0) return false;

        var bookmark = new Bookmark { UserId = userId, ContentId = id, CreatedAt = clock.UtcNow };
        db.Bookmarks.Add(bookmark);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.Entry(bookmark).State = EntityState.Detached;
        }

        return true;
    }

    public async Task RemoveBookmarkAsync(int userId, int contentId, CancellationToken cancellationToken = default)
        => await db.Bookmarks
            .Where(b => b.UserId == userId && b.ContentId == contentId)
            .ExecuteDeleteAsync(cancellationToken);

    public async Task<IReadOnlyList<ContentCardRow>> GetBookmarksAsync(int userId, AgeGroupOption ageGroup, int take, CancellationToken cancellationToken = default)
    {
        if (take <= 0) return [];

        var visible = PublishedFor(ageGroup);

        return await (from b in db.Bookmarks.AsNoTracking()
                      where b.UserId == userId
                      join c in visible on b.ContentId equals c.Id
                      orderby b.CreatedAt descending, c.Id descending
                      select new ContentCardRow(c.Id, c.Title, c.Slug, c.Summary, c.Format, c.ThumbnailKey, c.ReadWatchMinutes, c.PublishedAt))
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    private async Task<int?> FindVisibleContentIdAsync(string slug, AgeGroupOption ageGroup, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug)) return null;

        return await PublishedFor(ageGroup)
            .Where(c => c.Slug == slug)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>محتوای منتشرشده‌ی مجاز برای رده‌ی سنی (همان قاعده‌ی همه‌ی پرس‌وجوهای عمومی).</summary>
    private IQueryable<ContentItem> PublishedFor(AgeGroupOption ageGroup)
        => db.ContentItems
            .AsNoTracking()
            .Where(c => c.Status == ContentStatus.Published)
            .VisibleForAgeGroup(ageGroup);
}
