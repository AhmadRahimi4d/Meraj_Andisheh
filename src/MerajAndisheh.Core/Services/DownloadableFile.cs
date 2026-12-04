namespace MerajAndisheh.Core.Services;

/// <summary>فایلی که اجازه‌ی دانلود دارد، همراه با نشانی محتوا (برای بازگشت پس از ورود).</summary>
public sealed record DownloadableFile(
    int FileId,
    int ContentId,
    string ContentSlug,
    string StorageKey,
    string FileName,
    string MimeType);
