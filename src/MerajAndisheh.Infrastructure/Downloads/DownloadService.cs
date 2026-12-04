using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Downloads;

/// <summary>
/// دانلود فایل محتوا (مرحله‌ی ۱۴). فایل فقط از محتوای «منتشرشده‌ی مجاز برای رده‌ی سنی» داده می‌شود؛
/// پس پیش‌نویس، بایگانی‌شده و محتوای غیرمجاز برای کودک هرگز دانلود نمی‌شود.
/// </summary>
public sealed class DownloadService(AppDbContext db, IClock clock) : IDownloadService
{
    public async Task<DownloadableFile?> ResolveAsync(int fileId, AgeGroupOption ageGroup, CancellationToken cancellationToken = default)
    {
        var row = await db.ContentItems
            .AsNoTracking()
            .Where(c => c.Status == ContentStatus.Published)
            .VisibleForAgeGroup(ageGroup)
            .SelectMany(c => c.Files, (c, f) => new
            {
                c.Slug,
                f.Id,
                f.ContentId,
                f.Kind,
                f.StorageType,
                f.StorageKey,
                f.IsDownloadable,
                f.OriginalFileName
            })
            .Where(x => x.Id == fileId
                        && (x.Kind == FileKind.Main || x.Kind == FileKind.Attachment)
                        && x.StorageType != StorageType.External
                        && x.IsDownloadable
                        && x.StorageKey != null)
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null || !StorageKeyRules.IsValid(row.StorageKey)) return null;

        var extension = StorageKeyRules.ExtensionOf(row.StorageKey) ?? string.Empty;
        var name = string.IsNullOrWhiteSpace(row.OriginalFileName) ? "download." + extension : row.OriginalFileName;

        return new DownloadableFile(
            row.Id,
            row.ContentId,
            row.Slug,
            row.StorageKey!,
            name,
            FileTypeRules.MimeTypeFor(extension));
    }

    public async Task RecordAsync(int userId, DownloadableFile file, int? ageGroupId, CancellationToken cancellationToken = default)
    {
        db.DownloadEvents.Add(new DownloadEvent
        {
            Kind = DownloadKind.File,
            ContentId = file.ContentId,
            FileId = file.FileId,
            UserId = userId,
            AgeGroupId = ageGroupId,
            OccurredAt = clock.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        // اتمیک؛ از روی مقدار خوانده‌شده نوشته نمی‌شود
        await db.ContentItems
            .Where(c => c.Id == file.ContentId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.DownloadCount, c => c.DownloadCount + 1), cancellationToken);
    }
}
