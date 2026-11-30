using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Core.Services;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Models.Admin;

/// <summary>
/// تبدیل خطای ذخیره‌ی محتوا و شرط‌های ناقص انتشار به متن فارسی از resx
/// (کلیدها: Panel.Content.Error.* ، Panel.Content.Publish.Error.* و برای فایل رد‌شده Panel.Upload.Error.*).
/// </summary>
public static class ContentErrorMessages
{
    public static string For(IStringLocalizer localizer, ContentSaveResult result)
    {
        // دلیل دقیق رد فایل از متن‌های آپلود مرحله‌ی ۷ می‌آید
        if (result.UploadError is not null)
            return localizer["Panel.Upload.Error." + result.UploadError, result.Argument ?? 0].Value;

        return localizer["Panel.Content.Error." + result.Error, result.Argument ?? 0].Value;
    }

    public static string For(IStringLocalizer localizer, ContentSaveError error)
        => localizer["Panel.Content.Error." + error, 0].Value;

    public static string For(IStringLocalizer localizer, PublishError error)
    {
        var argument = error switch
        {
            PublishError.TitleTooLong => MerajAndisheh.Core.Domain.ContentLimits.TitleMaxLength,
            PublishError.SummaryTooLong => MerajAndisheh.Core.Domain.ContentLimits.SummaryMaxLength,
            _ => 0
        };

        return localizer["Panel.Content.Publish.Error." + error, argument].Value;
    }
}
