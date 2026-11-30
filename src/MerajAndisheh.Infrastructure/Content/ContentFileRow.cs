using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>یک فایل یا لینک خارجیِ ثبت‌شده برای محتوا.</summary>
public sealed record ContentFileRow(
    int Id,
    FileKind Kind,
    StorageType StorageType,
    string OriginalFileName,
    string MimeType,
    long? SizeBytes,
    string? ExternalUrl,
    bool IsDownloadable);
