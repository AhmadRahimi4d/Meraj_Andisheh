using MerajAndisheh.Infrastructure.Home;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Models.Admin;

/// <summary>تبدیل نتیجه‌ی ناموفق مدیریت صفحه‌ی اصلی به متن فارسی از resx (کلیدها: Panel.Home.Error.* و برای تصویر Panel.Upload.Error.*).</summary>
public static class HomeErrorMessages
{
    public static string For(IStringLocalizer localizer, HomeResult result)
    {
        // دلیل دقیق رد تصویر از متن‌های آپلود مرحله‌ی ۷ می‌آید
        if (result.Error == MerajAndisheh.Core.Services.HomeError.ImageInvalid && result.UploadError is not null)
            return localizer["Panel.Upload.Error." + result.UploadError, result.Argument ?? 0].Value;

        return localizer["Panel.Home.Error." + result.Error, result.Argument ?? 0].Value;
    }
}
