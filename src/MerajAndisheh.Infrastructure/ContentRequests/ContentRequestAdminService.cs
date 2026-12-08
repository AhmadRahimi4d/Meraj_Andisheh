using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.ContentRequests;

/// <summary>مدیریت درخواست‌های محتوا در پنل (مرحله‌ی ۱۷): فهرست، وضعیت، یادداشت و لینک به محتوای منتشرشده.</summary>
public sealed class ContentRequestAdminService(AppDbContext db, IClock clock) : IContentRequestAdminService
{
    public async Task<PagedResult<ContentRequestAdminRow>> GetListAsync(
        ContentRequestStatus? status, string? query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);

        var requests = db.ContentRequests.AsNoTracking().AsQueryable();
        if (status is ContentRequestStatus wanted) requests = requests.Where(r => r.Status == wanted);

        var text = query?.Trim();
        if (!string.IsNullOrEmpty(text)) requests = requests.Where(r => r.Title.Contains(text));

        var joined = from r in requests
                     join u in db.Users.AsNoTracking() on r.UserId equals u.Id into users
                     from u in users.DefaultIfEmpty()
                     join c in db.ContentItems.AsNoTracking() on r.LinkedContentId equals c.Id into contents
                     from c in contents.DefaultIfEmpty()
                     select new
                     {
                         r.Id,
                         r.Title,
                         AuthorName = u == null ? null : u.DisplayName,
                         r.Status,
                         LinkedTitle = c == null ? null : c.Title,
                         r.CreatedAt
                     };

        var total = await joined.CountAsync(cancellationToken);

        // ثبت‌شده‌ها قدیمی‌ترین اول (نوبتی)؛ بقیه و «همه» جدیدترین اول
        var ordered = status == ContentRequestStatus.Submitted
            ? joined.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            : joined.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id);

        var rows = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        return new PagedResult<ContentRequestAdminRow>(
            rows.Select(x => new ContentRequestAdminRow(x.Id, x.Title, x.AuthorName, x.Status, x.LinkedTitle, x.CreatedAt)).ToList(),
            page, pageSize, total);
    }

    public Task<int> CountSubmittedAsync(CancellationToken cancellationToken = default)
        => db.ContentRequests.CountAsync(r => r.Status == ContentRequestStatus.Submitted, cancellationToken);

    public async Task<ContentRequestAdminDetail?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await (from r in db.ContentRequests.AsNoTracking()
                         where r.Id == id
                         join u in db.Users.AsNoTracking() on r.UserId equals u.Id into users
                         from u in users.DefaultIfEmpty()
                         join c in db.ContentItems.AsNoTracking() on r.LinkedContentId equals c.Id into contents
                         from c in contents.DefaultIfEmpty()
                         select new
                         {
                             r.Id,
                             r.Title,
                             r.Description,
                             r.Link,
                             r.Status,
                             r.AdminNote,
                             AuthorName = u == null ? null : u.DisplayName,
                             AuthorAgeGroupId = u == null ? (int?)null : u.AgeGroupId,
                             r.LinkedContentId,
                             LinkedTitle = c == null ? null : c.Title,
                             LinkedSlug = c == null || c.Status != ContentStatus.Published ? null : c.Slug,
                             r.CreatedAt,
                             r.UpdatedAt
                         })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null) return null;

        // رده‌ی سنی فعلیِ پروفایل درخواست‌دهنده (برای اطلاع مدیر؛ مثلاً برای تشخیص کودک بودن)
        string? ageGroupName = null;
        if (row.AuthorAgeGroupId is int groupId)
        {
            ageGroupName = await db.AgeGroups
                .AsNoTracking()
                .Where(a => a.Id == groupId)
                .Select(a => a.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return new ContentRequestAdminDetail(
            row.Id, row.Title, row.Description, row.Link, row.Status, row.AdminNote,
            row.AuthorName, ageGroupName, row.LinkedContentId, row.LinkedTitle, row.LinkedSlug,
            row.CreatedAt, row.UpdatedAt);
    }

    public async Task<ContentRequestUpdateResult> UpdateAsync(
        int id, ContentRequestStatus status, string? note, CancellationToken cancellationToken = default)
    {
        if (ContentRequestRules.IsNoteTooLong(note)) return ContentRequestUpdateResult.NoteTooLong;

        var request = await db.ContentRequests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (request is null) return ContentRequestUpdateResult.NotFound;

        request.Status = status;
        request.AdminNote = ContentRequestRules.CleanNote(note);

        // لینک محتوا فقط برای «انجام‌شده» معنی دارد
        if (!ContentRequestRules.CanLinkContent(status)) request.LinkedContentId = null;

        request.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return ContentRequestUpdateResult.Updated;
    }

    public async Task<ContentRequestLinkResult> LinkContentAsync(int id, int contentId, CancellationToken cancellationToken = default)
    {
        var request = await db.ContentRequests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (request is null) return ContentRequestLinkResult.NotFound;
        if (!ContentRequestRules.CanLinkContent(request.Status)) return ContentRequestLinkResult.NotDone;

        var published = await db.ContentItems
            .AsNoTracking()
            .AnyAsync(c => c.Id == contentId && c.Status == ContentStatus.Published, cancellationToken);
        if (!published) return ContentRequestLinkResult.ContentNotFound;

        request.LinkedContentId = contentId;
        request.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return ContentRequestLinkResult.Linked;
    }

    public async Task<bool> UnlinkContentAsync(int id, CancellationToken cancellationToken = default)
    {
        var request = await db.ContentRequests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (request is null) return false;

        request.LinkedContentId = null;
        request.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<IReadOnlyList<ContentLinkCandidate>> SearchPublishedContentAsync(
        string? query, int take, CancellationToken cancellationToken = default)
    {
        var normalized = SearchTextNormalizer.Normalize(query);
        if (string.IsNullOrWhiteSpace(normalized) || take <= 0) return [];

        // SearchText نرمال‌شده‌ی عنوان و خلاصه و ... است (بخش ۳.۷)؛ عبارت جستجو هم نرمال می‌شود
        return await db.ContentItems
            .AsNoTracking()
            .Where(c => c.Status == ContentStatus.Published && c.SearchText.Contains(normalized))
            .OrderByDescending(c => c.PublishedAt)
            .ThenByDescending(c => c.Id)
            .Take(take)
            .Select(c => new ContentLinkCandidate(c.Id, c.Title, c.Slug))
            .ToListAsync(cancellationToken);
    }
}
