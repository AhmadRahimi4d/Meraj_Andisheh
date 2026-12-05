using System.Globalization;
using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Comments;

/// <summary>
/// نظرات زیر محتوا (مرحله‌ی ۱۶، بخش ۳.۱۲). «کودک بودن» از رده‌ی سنی پروفایل نویسنده در لحظه‌ی ثبت تعیین می‌شود
/// (نه کوکی) و در نظر ذخیره می‌شود. ثبت فقط روی محتوای منتشرشده‌ی مجاز برای رده‌ی سنی بیننده ممکن است.
/// </summary>
public sealed class CommentService(AppDbContext db, IClock clock) : ICommentService
{
    public async Task<int> GetMaxLengthAsync(CancellationToken cancellationToken = default)
    {
        var raw = await db.SiteSettings
            .AsNoTracking()
            .Where(s => s.Key == SiteSettingKeys.CommentsMaxLength)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(cancellationToken);

        return int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value is > 0 and <= CommentRules.DefaultMaxLength
            ? value
            : CommentRules.DefaultMaxLength;
    }

    public async Task<IReadOnlyList<CommentView>> GetForContentAsync(
        int contentId, int? viewerUserId, bool viewerIsModerator, CancellationToken cancellationToken = default)
    {
        var viewerId = viewerUserId ?? -1;

        var rows = await (from c in db.Comments.AsNoTracking()
                          where c.ContentId == contentId
                                && (c.Status == CommentStatus.Published
                                    || (c.Status == CommentStatus.Pending && (viewerIsModerator || c.UserId == viewerId)))
                          join u in db.Users.AsNoTracking() on c.UserId equals u.Id into users
                          from u in users.DefaultIfEmpty()
                          orderby c.CreatedAt, c.Id
                          select new { c.Id, AuthorName = u == null ? null : u.DisplayName, c.Body, c.CreatedAt, c.Status, c.UserId })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new CommentView(
                r.Id,
                r.AuthorName,
                r.Body,
                r.CreatedAt,
                r.Status == CommentStatus.Pending,
                viewerUserId is not null && r.UserId == viewerUserId))
            .ToList();
    }

    public async Task<CommentPostResult> PostAsync(
        int userId, string slug, string? body, AgeGroupOption viewerAgeGroup, CancellationToken cancellationToken = default)
    {
        var author = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.AgeGroupId })
            .FirstOrDefaultAsync(cancellationToken);
        if (author is null) return new CommentPostResult(CommentPostStatus.UserNotFound);

        var contentId = string.IsNullOrWhiteSpace(slug)
            ? null
            : await db.ContentItems
                .AsNoTracking()
                .Where(c => c.Status == ContentStatus.Published && c.Slug == slug)
                .VisibleForAgeGroup(viewerAgeGroup)
                .Select(c => (int?)c.Id)
                .FirstOrDefaultAsync(cancellationToken);
        if (contentId is null) return new CommentPostResult(CommentPostStatus.ContentNotFound);

        var validation = CommentRules.Validate(body, await GetMaxLengthAsync(cancellationToken));
        if (validation != CommentValidation.Ok)
        {
            return new CommentPostResult(validation switch
            {
                CommentValidation.Empty => CommentPostStatus.Empty,
                CommentValidation.TooLong => CommentPostStatus.TooLong,
                _ => CommentPostStatus.HasLink
            });
        }

        var now = clock.UtcNow;
        var since = now.AddHours(-1);
        var recent = await db.Comments.CountAsync(c => c.UserId == userId && c.CreatedAt > since, cancellationToken);
        if (recent >= CommentRules.MaxPerHour) return new CommentPostResult(CommentPostStatus.RateLimited);

        string? ageKey = null;
        if (author.AgeGroupId is int groupId)
        {
            ageKey = await db.AgeGroups.AsNoTracking().Where(a => a.Id == groupId).Select(a => a.Key).FirstOrDefaultAsync(cancellationToken);
        }

        var text = CommentRules.Clean(body)!;
        var blockedWords = await db.BlockedWords.AsNoTracking().Select(w => w.Word).ToListAsync(cancellationToken);
        var status = CommentRules.InitialStatus(CommentRules.IsChild(ageKey), CommentRules.ContainsBlockedWord(text, blockedWords));

        db.Comments.Add(new Comment
        {
            ContentId = contentId.Value,
            UserId = userId,
            Body = text,
            Status = status,
            AuthorAgeGroupId = author.AgeGroupId,
            CreatedAt = now
        });
        await db.SaveChangesAsync(cancellationToken);

        return new CommentPostResult(CommentPostStatus.Created, status);
    }

    public async Task<bool> ReportAsync(int userId, int commentId, string? reason, CancellationToken cancellationToken = default)
    {
        var cleaned = CommentRules.CleanReportReason(reason);
        if (cleaned is null) return false;

        var target = await db.Comments
            .AsNoTracking()
            .Where(c => c.Id == commentId && c.Status == CommentStatus.Published)
            .Select(c => new { c.UserId })
            .FirstOrDefaultAsync(cancellationToken);
        if (target is null || target.UserId == userId) return false;

        // هر کاربر برای هر نظر یک گزارش؛ تکراری بی‌صدا نادیده می‌ماند
        if (await db.CommentReports.AnyAsync(r => r.CommentId == commentId && r.UserId == userId, cancellationToken)) return true;

        db.CommentReports.Add(new CommentReport { CommentId = commentId, UserId = userId, Reason = cleaned, CreatedAt = clock.UtcNow });
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
