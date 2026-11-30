namespace MerajAndisheh.Core.Services;

/// <summary>
/// دلیل رد شدن ذخیره‌ی محتوا (پیش‌نویس). فقط کد است؛ متن فارسی هر کد از resx می‌آید با کلید
/// Panel.Content.Error.{نام کد}. شرط‌های «انتشار» جدا هستند (PublishError).
/// </summary>
public enum ContentSaveError
{
    NotFound = 1,
    TitleRequired,
    TitleTooLong,
    SummaryTooLong,
    FormatRequired,
    BodyTooLong,
    ReadWatchInvalid,
    ImpactLevelNotFound,
    SourceTitleRequired,
    SourceTitleTooLong,
    SourceNoteTooLong,
    SourceUrlInvalid,
    ExternalUrlInvalid,

    /// <summary>فایل اصلی با قالب محتوا نمی‌خواند.</summary>
    MainFileTypeMismatch,

    /// <summary>در یک ذخیره‌سازی هم فایل اصلیِ آپلودی و هم لینک اصلی آمده؛ فقط یکی ممکن است.</summary>
    MainFileConflict,

    /// <summary>پیش‌نمایش فقط PDF است.</summary>
    PreviewMustBePdf,

    /// <summary>تصویر شاخص رد شد؛ دلیل دقیق در UploadError نتیجه است.</summary>
    ThumbnailInvalid,

    /// <summary>فایل رد شد؛ دلیل دقیق در UploadError نتیجه است.</summary>
    FileInvalid,

    /// <summary>این وضعیت اجازه‌ی این کار را نمی‌دهد (مثلاً بایگانی‌کردنِ محتوای بایگانی‌شده).</summary>
    InvalidStatus
}
