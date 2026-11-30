using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>
/// نتیجه‌ی ذخیره یا تغییر وضعیت محتوا. موفق: Error خالی (و Id). ناموفق: Error پر است؛ Argument عدد لازم برای متن
/// خطا (مثلاً سقف نویسه) و برای ThumbnailInvalid و FileInvalid، UploadError دلیل دقیق رد فایل است.
/// </summary>
public sealed record ContentSaveResult(int? Id, ContentSaveError? Error, UploadError? UploadError = null, int? Argument = null)
{
    public bool Succeeded => Error is null;

    public static ContentSaveResult Ok(int id) => new(id, null);

    public static ContentSaveResult Fail(ContentSaveError error, int? argument = null) => new(null, error, null, argument);

    public static ContentSaveResult UploadFail(ContentSaveError error, UploadError uploadError, int? limitMb)
        => new(null, error, uploadError, limitMb);
}
