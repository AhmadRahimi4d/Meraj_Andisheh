using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// فایلِ ذخیره‌شده. این مقادیر مستقیم در ContentFile ثبت می‌شوند (StorageKey، OriginalFileName، MimeType، SizeBytes).
/// </summary>
public sealed record StoredFile(
    string Key,
    string OriginalFileName,
    string MimeType,
    long SizeBytes,
    UploadCategory Category,
    StorageArea Area);
