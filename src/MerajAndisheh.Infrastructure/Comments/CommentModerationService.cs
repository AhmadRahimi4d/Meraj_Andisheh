using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Comments;

/// <summary>نظارت بر نظرات در پنل (مرحله‌ی ۱۶): صف، تأیید، پنهان‌کردن، حذف، گزارش‌ها و کلمات ممنوع.</summary>
public sealed class CommentModerationService(AppDbContext db, IClock clock) : ICommentModerationService
{
    public async Task<PagedResult<CommentAdminRow>> GetCommentsAsync(CommentStatus status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);

        var query = from c in db.Comments.AsNoTracking()
                    where c.Status == status
                    join ct in db.ContentItems.AsNoTracking() on c.ContentId equals ct.Id
                    join u in db.Users.AsNoTracking() on c.UserId equals u.Id into users
                    from u in users.DefaultIfEmpty()
                    join ag in db.AgeGroups.AsNoTracking() on c.AuthorAgeGroupId equals ag.Id into groups
                    from ag in groups.DefaultIfEmpty()
                    select new
                    {
                        c.Id,
                        ct.Title,
                        Slug = ct.Status == ContentStatus.Published ? ct.Slug : null,
                        AuthorName = u == null ? null : u.DisplayName,
                        AgeGroupName = ag == null ? null : ag.Name,
                        c.Body,
                        c.Status,
                        c.CreatedAt,
                        ReportCount = db.CommentReports.Count(r => r.CommentId == c.Id)
                    };

        var total = await query.CountAsync(cancellationToken);

        // صف تأیید: قدیمی‌ترین اول (نوبت‌دار)؛ بقیه: جدیدترین اول
        var ordered = status == CommentStatus.Pending
            ? query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            : query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id);

        var rows = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        return new PagedResult<CommentAdminRow>(
            rows.Select(r => new CommentAdminRow(r.Id, r.Title, r.Slug, r.AuthorName, r.AgeGroupName, r.Body, r.Status, r.CreatedAt, r.ReportCount)).ToList(),
            page, pageSize, total);
    }

    public Task<int> CountPendingAsync(CancellationToken cancellationToken = default)
        => db.Comments.CountAsync(c => c.Status == CommentStatus.Pending, cancellationToken);

    public Task<bool> ApproveAsync(int commentId, int moderatorId, CancellationToken cancellationToken = default)
        => SetStatusAsync(commentId, CommentStatus.Published, moderatorId, cancellationToken);

    public Task<bool> HideAsync(int commentId, int moderatorId, CancellationToken cancellationToken = default)
        => SetStatusAsync(commentId, CommentStatus.Hidden, moderatorId, cancellationToken);

    private async Task<bool> SetStatusAsync(int commentId, CommentStatus status, int moderatorId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        return await db.Comments
            .Where(c => c.Id == commentId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Status, status)
                .SetProperty(c => c.ModeratedById, (int?)moderatorId)
                .SetProperty(c => c.ModeratedAt, (DateTime?)now), cancellationToken) > 0;
    }

    public async Task<bool> DeleteAsync(int commentId, CancellationToken cancellationToken = default)
        => await db.Comments.Where(c => c.Id == commentId).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<PagedResult<CommentReportRow>> GetReportsAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);

        var query = from r in db.CommentReports.AsNoTracking()
                    join c in db.Comments.AsNoTracking() on r.CommentId equals c.Id
                    join ct in db.ContentItems.AsNoTracking() on c.ContentId equals ct.Id
                    join u in db.Users.AsNoTracking() on r.UserId equals u.Id into users
                    from u in users.DefaultIfEmpty()
                    select new { r.Id, r.CommentId, ct.Title, c.Body, c.Status, ReporterName = u == null ? null : u.DisplayName, r.Reason, r.CreatedAt };

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<CommentReportRow>(
            rows.Select(r => new CommentReportRow(r.Id, r.CommentId, r.Title, r.Body, r.Status, r.ReporterName, r.Reason, r.CreatedAt)).ToList(),
            page, pageSize, total);
    }

    public Task<int> DismissReportsAsync(int commentId, CancellationToken cancellationToken = default)
        => db.CommentReports.Where(r => r.CommentId == commentId).ExecuteDeleteAsync(cancellationToken);

    public async Task<IReadOnlyList<BlockedWordRow>> GetBlockedWordsAsync(CancellationToken cancellationToken = default)
        => await db.BlockedWords
            .AsNoTracking()
            .OrderBy(w => w.Word)
            .Select(w => new BlockedWordRow(w.Id, w.Word))
            .ToListAsync(cancellationToken);

    public async Task<bool> AddBlockedWordAsync(string? word, CancellationToken cancellationToken = default)
    {
        var normalized = CommentRules.NormalizeBlockedWord(word);
        if (normalized is null) return false;
        if (await db.BlockedWords.AnyAsync(w => w.Word == normalized, cancellationToken)) return false;

        var entity = new BlockedWord { Word = normalized };
        db.BlockedWords.Add(entity);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            // درخواست هم‌زمان همان کلمه را لحظه‌ای پیش اضافه کرده است
            db.Entry(entity).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> RemoveBlockedWordAsync(int id, CancellationToken cancellationToken = default)
        => await db.BlockedWords.Where(w => w.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
}
