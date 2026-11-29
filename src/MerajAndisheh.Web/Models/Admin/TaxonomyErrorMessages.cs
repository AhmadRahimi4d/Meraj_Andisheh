using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Taxonomy;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Models.Admin;

/// <summary>تبدیل نتیجه‌ی ناموفق مدیریت طبقه‌بندی به متن فارسی از resx (کلیدها: Panel.Taxonomy.Error.* و برای عکس Panel.Upload.Error.*).</summary>
public static class TaxonomyErrorMessages
{
    public static string For(IStringLocalizer localizer, TaxonomyResult result)
    {
        // دلیل دقیق رد عکس از متن‌های آپلود مرحله‌ی ۷ می‌آید
        if (result.Error == TaxonomyError.PhotoInvalid && result.UploadError is not null)
            return localizer["Panel.Upload.Error." + result.UploadError, result.Argument ?? 0].Value;

        return localizer["Panel.Taxonomy.Error." + result.Error, result.Argument ?? 0].Value;
    }
}
