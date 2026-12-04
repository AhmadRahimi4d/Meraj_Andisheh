using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// کدام فایل‌ها دکمه‌ی دانلود دارند (بخش ۳.۶): فایل اصلی و پیوست، آپلودشده روی خود سایت (نه لینک خارجی)،
/// با پرچم «قابل دانلود» روشن و کلید ذخیره‌سازی معتبر. فایل «پیش‌نمایش» فقط برای نمایش است و دانلود ندارد.
/// </summary>
public static class DownloadRules
{
    public static bool IsDownloadable(ContentFileView file)
        => file.Kind is FileKind.Main or FileKind.Attachment
           && file.StorageType != StorageType.External
           && file.IsDownloadable
           && StorageKeyRules.IsValid(file.StorageKey);

    /// <summary>فایل‌های قابل دانلود؛ فایل اصلی اول، بعد پیوست‌ها، درون هر گروه به ترتیب SortOrder.</summary>
    public static IReadOnlyList<ContentFileView> DownloadableFiles(IReadOnlyList<ContentFileView> files)
        => files
            .Where(IsDownloadable)
            .OrderBy(f => f.Kind == FileKind.Main ? 0 : 1)
            .ThenBy(f => f.SortOrder).ThenBy(f => f.Id)
            .ToList();
}
