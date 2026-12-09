using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Infrastructure.Home;

/// <summary>
/// نتیجه‌ی یک عملیات مدیریت صفحه‌ی اصلی (اسلاید، قفسه، صفحه‌ی ثابت). Argument عدد جایگزین {0} پیام است
/// (سقف طول، یا سقف حجم تصویر به مگابایت).
/// </summary>
public sealed record HomeResult(int? Id, HomeError? Error, UploadError? UploadError = null, int? Argument = null)
{
    public bool Succeeded => Error is null;

    public static HomeResult Ok(int id) => new(id, null);

    /// <summary>موفق، بدون شناسه (مثل حذف، جابه‌جایی یا تغییر وضعیت).</summary>
    public static HomeResult Done { get; } = new(null, null);

    public static HomeResult Fail(HomeError error, int? argument = null) => new(null, error, null, argument);

    public static HomeResult ImageFail(UploadError uploadError, int? limitMb)
        => new(null, HomeError.ImageInvalid, uploadError, limitMb);
}
