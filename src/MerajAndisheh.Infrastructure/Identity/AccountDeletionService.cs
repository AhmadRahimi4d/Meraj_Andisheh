using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.Identity;

/// <summary>
/// حذف حساب کاربر (بخش ۶.۷، مرحله‌ی ۱۵) در یک تراکنش:
/// ۱) لایک‌ها و علاقه‌مندی‌ها پاک می‌شود و شمارنده‌ی لایک محتواهای مربوط درست می‌شود؛
/// ۲) خود کاربر پاک می‌شود؛ جدول‌های Identity (نقش، ادعا، ورود) با کلید خارجی Cascade می‌روند و رویدادهای بازدید و دانلود
///    با UserId خالی می‌مانند (SetNull). نظرها (مرحله‌ی ۱۶) و درخواست‌های محتوا (مرحله‌ی ۱۷) هم می‌مانند؛ نظرها با نام «کاربر حذف‌شده» نمایش داده می‌شوند.
/// حساب همکار و مدیر کل حذف نمی‌شود (سازنده‌ی محتوا هستند؛ مدیر کل آن‌ها را مدیریت می‌کند).
/// </summary>
public sealed class AccountDeletionService(AppDbContext db, ILogger<AccountDeletionService> logger) : IAccountDeletionService
{
    public async Task<AccountDeletionResult> DeleteAsync(int userId, CancellationToken cancellationToken = default)
    {
        if (!await db.Users.AnyAsync(u => u.Id == userId, cancellationToken)) return AccountDeletionResult.NotFound;

        var isStaff = await (from ur in db.UserRoles
                             join r in db.Roles on ur.RoleId equals r.Id
                             where ur.UserId == userId && (r.Name == RoleNames.Staff || r.Name == RoleNames.SuperAdmin)
                             select ur.UserId)
            .AnyAsync(cancellationToken);
        if (isStaff) return AccountDeletionResult.NotAllowed;

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            var likedContentIds = await db.Likes
                .Where(l => l.UserId == userId)
                .Select(l => l.ContentId)
                .ToListAsync(cancellationToken);

            await db.Likes.Where(l => l.UserId == userId).ExecuteDeleteAsync(cancellationToken);
            await db.Bookmarks.Where(b => b.UserId == userId).ExecuteDeleteAsync(cancellationToken);

            foreach (var contentId in likedContentIds)
            {
                var count = await db.Likes.CountAsync(l => l.ContentId == contentId, cancellationToken);
                await db.ContentItems
                    .Where(c => c.Id == contentId)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.LikeCount, count), cancellationToken);
            }

            // مرحله‌ی ۱۶: گزارش‌های این کاربر می‌مانند با UserId خالی (کلید خارجی Restrict است)؛ نظرهایش با SetNull می‌مانند
            await db.CommentReports
                .Where(r => r.UserId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.UserId, (int?)null), cancellationToken);

            // مرحله‌ی ۱۷: درخواست‌های محتوای این کاربر می‌مانند با UserId خالی (کلید خارجی Restrict است)
            await db.ContentRequests
                .Where(r => r.UserId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.UserId, (int?)null), cancellationToken);

            var deleted = await db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return deleted > 0 ? AccountDeletionResult.Deleted : AccountDeletionResult.NotFound;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Could not delete account {UserId}", userId);
            return AccountDeletionResult.Failed;
        }
    }
}
