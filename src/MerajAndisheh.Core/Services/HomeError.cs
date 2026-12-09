namespace MerajAndisheh.Core.Services;

/// <summary>
/// دلیل رد شدن یک عملیات مدیریت صفحه‌ی اصلی (مرحله‌ی ۱۸). فقط کد است؛ متن فارسی هر کد از resx
/// با کلید Panel.Home.Error.{نام کد} می‌آید.
/// </summary>
public enum HomeError
{
    NotFound = 1,
    TitleRequired,
    TitleTooLong,
    SubtitleTooLong,
    LinkInvalid,
    LinkTooLong,

    /// <summary>اسلاید جدید تصویر لازم دارد.</summary>
    ImageRequired,

    /// <summary>تصویر رد شد؛ دلیل دقیق در UploadError نتیجه است.</summary>
    ImageInvalid,

    AgeGroupNotFound,
    TopicRequired,
    TopicNotFound,
    SlugRequired,
    SlugInvalid,
    SlugDuplicate,
    BodyRequired,
    BodyTooLong
}
