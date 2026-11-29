using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>
/// نتیجه‌ی یک عملیات مدیریت طبقه‌بندی. موفق: Error خالی (و Id برای ساخت/ویرایش). ناموفق: Error پر است؛
/// Argument عدد لازم برای متن خطا (مثلاً سقف نویسه) و برای PhotoInvalid، UploadError دلیل دقیق رد عکس است.
/// </summary>
public sealed record TaxonomyResult(int? Id, TaxonomyError? Error, UploadError? UploadError = null, int? Argument = null)
{
    public bool Succeeded => Error is null;

    public static TaxonomyResult Ok(int id) => new(id, null);

    /// <summary>موفق، بدون شناسه (مثل حذف یا تغییر وضعیت).</summary>
    public static TaxonomyResult Done { get; } = new(null, null);

    public static TaxonomyResult Fail(TaxonomyError error, int? argument = null) => new(null, error, null, argument);

    public static TaxonomyResult PhotoFail(UploadError uploadError, int? limitMb)
        => new(null, TaxonomyError.PhotoInvalid, uploadError, limitMb);
}
