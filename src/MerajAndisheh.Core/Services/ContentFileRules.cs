using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// قواعد فایل‌های یک محتوا (بخش‌های ۳.۴ و ۳.۵): «فایل اصلی» باید با قالب محتوا بخواند
/// (مثلاً قالب ویدیو فایل png نمی‌پذیرد) و «پیش‌نمایش» فقط PDF است (نسخه‌ی PDF اسلایدها یا اسناد). منطق خالص.
/// </summary>
public static class ContentFileRules
{
    /// <summary>آیا این فایل می‌تواند «فایل اصلی» محتوایی با این قالب باشد؟ مقاله هر نوعی را می‌پذیرد.</summary>
    public static bool IsMainFileAllowed(ContentFormat format, UploadCategory category, string extension)
        => format switch
        {
            ContentFormat.Video or ContentFormat.Film => category == UploadCategory.Video,
            ContentFormat.Audio => category == UploadCategory.Audio,
            ContentFormat.Image => category == UploadCategory.Image,
            ContentFormat.Pdf => extension == "pdf",
            ContentFormat.Presentation => category == UploadCategory.Presentation,
            ContentFormat.Document or ContentFormat.Book => category == UploadCategory.Document,
            ContentFormat.Article => true,
            _ => false
        };

    /// <summary>پیش‌نمایش فقط فایل PDF است (با PDF.js نمایش داده می‌شود).</summary>
    public static bool IsPreviewFileAllowed(string extension) => extension == "pdf";
}
