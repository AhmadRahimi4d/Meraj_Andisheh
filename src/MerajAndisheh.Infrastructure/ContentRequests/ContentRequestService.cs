using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.ContentRequests;

/// <summary>
/// درخواست محتوا برای کاربر ثبت‌نام‌شده (مرحله‌ی ۱۷، بخش ۳.۱۳). همه‌ی خواندن‌ها فقط با شناسه‌ی خود کاربر انجام می‌شود؛
/// کاربر هیچ‌وقت درخواست دیگران را نمی‌بیند. کاربر ویرایش یا حذف درخواست ندارد.
/// </summary>
public sealed class ContentRequestService(AppDbContext db, IClock clock) : IContentRequestService
{
    public async Task<IReadOnlyList<MyContentRequestView>> GetMineAsync(
        int userId, AgeGroupOption viewerAgeGroup, CancellationToken cancellationToken = default)
    {
        var rows = await db.ContentRequests
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Select(r => new
            {
                r.Id,
                r.Title,
                r.Description,
                r.Link,
                r.Status,
                r.AdminNote,
                r.LinkedContentId,
                r.CreatedAt,
                r.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        var linkedIds = rows
            .Where(r => r.LinkedContentId != null)
            .Select(r => r.LinkedContentId!.Value)
            .Distinct()
            .ToList();

        var titles = new Dictionary<int, string>();
        var visibleSlugs = new Dictionary<int, string>();

        if (linkedIds.Count > 0)
        {
            titles = await db.ContentItems
                .AsNoTracking()
                .Where(c => linkedIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Title, cancellationToken);

            // لینک فقط برای محتوای منتشرشده‌ی مجاز برای رده‌ی سنی بیننده (کودک: فیلتر سخت)
            visibleSlugs = await db.ContentItems
                .AsNoTracking()
                .Where(c => linkedIds.Contains(c.Id) && c.Status == ContentStatus.Published)
                .VisibleForAgeGroup(viewerAgeGroup)
                .ToDictionaryAsync(c => c.Id, c => c.Slug, cancellationToken);
        }

        var result = new List<MyContentRequestView>(rows.Count);
        foreach (var row in rows)
        {
            string? linkedTitle = null;
            string? linkedSlug = null;
            if (row.LinkedContentId is int linkedId)
            {
                if (titles.TryGetValue(linkedId, out var title)) linkedTitle = title;
                if (visibleSlugs.TryGetValue(linkedId, out var slug)) linkedSlug = slug;
            }

            result.Add(new MyContentRequestView(
                row.Id, row.Title, row.Description, row.Link, row.Status, row.AdminNote,
                linkedTitle, linkedSlug, row.CreatedAt, row.UpdatedAt));
        }

        return result;
    }

    public async Task<int> CountOpenAsync(int userId, CancellationToken cancellationToken = default)
        => await db.ContentRequests.CountAsync(
            r => r.UserId == userId
                 && (r.Status == ContentRequestStatus.Submitted || r.Status == ContentRequestStatus.InProgress),
            cancellationToken);

    public async Task<ContentRequestSubmitResult> SubmitAsync(
        int userId, string? title, string? description, string? link, CancellationToken cancellationToken = default)
    {
        if (!await db.Users.AnyAsync(u => u.Id == userId, cancellationToken))
            return new ContentRequestSubmitResult(ContentRequestSubmitStatus.UserNotFound);

        var validation = ContentRequestRules.Validate(title, description, link);
        if (validation != ContentRequestValidation.Ok)
        {
            return new ContentRequestSubmitResult(validation switch
            {
                ContentRequestValidation.TitleEmpty => ContentRequestSubmitStatus.TitleEmpty,
                ContentRequestValidation.TitleTooLong => ContentRequestSubmitStatus.TitleTooLong,
                ContentRequestValidation.DescriptionEmpty => ContentRequestSubmitStatus.DescriptionEmpty,
                ContentRequestValidation.DescriptionTooLong => ContentRequestSubmitStatus.DescriptionTooLong,
                _ => ContentRequestSubmitStatus.LinkInvalid
            });
        }

        // سقف ۳ درخواست باز (ثبت‌شده یا در حال انجام)
        if (await CountOpenAsync(userId, cancellationToken) >= ContentRequestRules.MaxOpenPerUser)
            return new ContentRequestSubmitResult(ContentRequestSubmitStatus.LimitReached);

        var now = clock.UtcNow;
        var entity = new ContentRequest
        {
            UserId = userId,
            Title = ContentRequestRules.CleanTitle(title)!,
            Description = ContentRequestRules.CleanDescription(description)!,
            Link = ContentRequestRules.NormalizeLink(link, out _),
            Status = ContentRequestStatus.Submitted,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.ContentRequests.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return new ContentRequestSubmitResult(ContentRequestSubmitStatus.Created, entity.Id);
    }
}
