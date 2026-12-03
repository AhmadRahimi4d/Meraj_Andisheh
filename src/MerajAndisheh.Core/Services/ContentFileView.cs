using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>یک فایل محتوا برای صفحه‌ی جزئیات (بدون وابستگی به EF).</summary>
public sealed record ContentFileView(
    int Id,
    FileKind Kind,
    StorageType StorageType,
    string? StorageKey,
    string? ExternalUrl,
    string OriginalFileName,
    string MimeType,
    long? SizeBytes,
    bool IsDownloadable,
    int SortOrder)
{
    /// <summary>پسوند کوچک‌شده: از کلید ذخیره‌سازی (معتبر)، وگرنه از نام اصلی.</summary>
    public string? Extension
        => StorageKeyRules.ExtensionOf(StorageKey) ?? FileTypeRules.NormalizeExtension(OriginalFileName);
}
