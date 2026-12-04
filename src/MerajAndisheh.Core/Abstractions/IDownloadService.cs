using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>دانلود فایل محتوا برای کاربر ثبت‌نام‌شده (مرحله‌ی ۱۴).</summary>
public interface IDownloadService
{
    /// <summary>
    /// فایلی که دانلودش مجاز است، یا null (۴۰۴): فایل اصلی یا پیوستِ آپلودشده با IsDownloadable روشن و کلید معتبر،
    /// از محتوای منتشرشده‌ی مجاز برای رده‌ی سنی. فایل خارجی و پیش‌نمایش هرگز.
    /// </summary>
    Task<DownloadableFile?> ResolveAsync(int fileId, AgeGroupOption ageGroup, CancellationToken cancellationToken = default);

    /// <summary>یک DownloadEvent (Kind = File) می‌سازد و DownloadCount محتوا را اتمیک یکی زیاد می‌کند.</summary>
    Task RecordAsync(int userId, DownloadableFile file, int? ageGroupId, CancellationToken cancellationToken = default);
}
