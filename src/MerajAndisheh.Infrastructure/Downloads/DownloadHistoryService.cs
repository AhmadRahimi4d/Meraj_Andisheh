using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Downloads;

/// <summary>
/// تاریخچه‌ی دانلود فایل‌های یک کاربر (مرحله‌ی ۱۵). عنوان همه‌ی دانلودها دیده می‌شود؛ لینک به محتوا فقط وقتی است که محتوا
/// هنوز منتشرشده و برای رده‌ی سنی فعلی مجاز باشد.
/// </summary>
public sealed class DownloadHistoryService(AppDbContext db) : IDownloadHistoryService
{
    public async Task<IReadOnlyList<DownloadHistoryRow>> GetAsync(int userId, AgeGroupOption ageGroup, int take, CancellationToken cancellationToken = default)
    {
        if (take <= 0) return [];

        var rows = await (from e in db.DownloadEvents.AsNoTracking()
                          where e.UserId == userId && e.Kind == DownloadKind.File
                          join c in db.ContentItems.AsNoTracking() on e.ContentId equals c.Id
                          join f in db.ContentFiles.AsNoTracking() on e.FileId equals f.Id into files
                          from f in files.DefaultIfEmpty()
                          orderby e.OccurredAt descending, e.Id descending
                          select new { e.OccurredAt, ContentId = c.Id, c.Title, c.Slug, FileName = f == null ? null : f.OriginalFileName })
            .Take(take)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0) return [];

        var ids = rows.Select(r => r.ContentId).Distinct().ToList();
        var viewable = (await db.ContentItems
                .AsNoTracking()
                .Where(c => c.Status == ContentStatus.Published)
                .VisibleForAgeGroup(ageGroup)
                .Where(c => ids.Contains(c.Id))
                .Select(c => c.Id)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        return rows
            .Select(r => new DownloadHistoryRow(r.OccurredAt, r.Title, viewable.Contains(r.ContentId) ? r.Slug : null, r.FileName))
            .ToList();
    }
}
