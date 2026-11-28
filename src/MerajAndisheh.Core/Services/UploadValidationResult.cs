using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// نتیجه‌ی اعتبارسنجی یک آپلود. در حالت موفق Extension، MimeType و Category پر است؛
/// در حالت خطا Error پر است (و برای TooLarge، سقف مجاز به مگابایت در LimitMb).
/// </summary>
public sealed record UploadValidationResult(
    UploadCategory? Category,
    string? Extension,
    string? MimeType,
    UploadError? Error,
    int? LimitMb = null)
{
    public bool IsValid => Error is null;

    public static UploadValidationResult Fail(UploadError error, int? limitMb = null)
        => new(null, null, null, error, limitMb);

    public static UploadValidationResult Ok(UploadCategory category, string extension, string mimeType)
        => new(category, extension, mimeType, null);
}
