using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>نوع پخش‌کننده‌ی درون‌سایتی (بخش ۳.۵).</summary>
public enum PlayerKind
{
    /// <summary>پخش‌کننده‌ای وجود ندارد (مثلاً مقاله‌ی بدون فایل).</summary>
    None = 0,
    Video = 1,
    Audio = 2,
    Image = 3,
    Pdf = 4,

    /// <summary>iframe ویدیوی خارجی مجاز (آپارات).</summary>
    Embed = 5,

    /// <summary>لینک خارجی غیرمجاز برای تعبیه ← دکمه‌ی «مشاهده در منبع».</summary>
    ExternalLink = 6,

    /// <summary>کارت اطلاعات فایل (Word، پاورپوینت و بقیه؛ دانلود در مرحله‌ی ۱۴).</summary>
    FileInfo = 7
}

/// <summary>
/// انتخاب پخش‌کننده بر اساس «نوع فایل» (پسوند)، نه نام قالب (مرحله‌ی ۱۳):
/// mp4/webm ویدیو؛ mp3/m4a/ogg صوت؛ png/jpg/jpeg/webp تصویر با زوم؛ pdf نمایشگر PDF؛ بقیه کارت اطلاعات.
/// فقط همین چهار نوع از مسیر /stream خدمت‌رسانی می‌شوند؛ پسوند دیگر (docx، pptx، zip و ...) فقط با دانلودِ
/// کاربر ثبت‌نام‌شده (مرحله‌ی ۱۴) در دسترس است، نه از /stream.
/// </summary>
public static class MediaPlayerRules
{
    public static PlayerKind KindFor(string? extension)
    {
        if (string.IsNullOrEmpty(extension)) return PlayerKind.FileInfo;

        if (!FileTypeRules.TryGet(extension, out var category, out _)) return PlayerKind.FileInfo;

        return category switch
        {
            UploadCategory.Video => PlayerKind.Video,
            UploadCategory.Audio => PlayerKind.Audio,
            UploadCategory.Image => PlayerKind.Image,
            UploadCategory.Document when extension == "pdf" => PlayerKind.Pdf,
            _ => PlayerKind.FileInfo
        };
    }

    /// <summary>آیا فایل با این پسوند از /stream برای پخش درون‌سایتی داده می‌شود؟</summary>
    public static bool IsStreamable(string? extension)
        => KindFor(extension) is PlayerKind.Video or PlayerKind.Audio or PlayerKind.Image or PlayerKind.Pdf;
}
