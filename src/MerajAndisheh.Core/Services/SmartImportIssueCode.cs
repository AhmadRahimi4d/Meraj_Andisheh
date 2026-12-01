namespace MerajAndisheh.Core.Services;

/// <summary>
/// مشکل‌های خروجی هوش مصنوعی در «ورود هوشمند» (مرحله‌ی ۱۰). فقط کد است؛ متن فارسی هر کد از resx می‌آید
/// با کلید Panel.SmartImport.Issue.{نام کد}. کدهای «خطا» جلوی ساخت پیش‌نویس را می‌گیرند و کدهای «هشدار» فقط اطلاع می‌دهند.
/// </summary>
public enum SmartImportIssueCode
{
    // ---- خطا
    /// <summary>متنی چسبانده نشده است.</summary>
    EmptyInput = 1,

    /// <summary>متن چسبانده‌شده از سقف مجاز بلندتر است.</summary>
    InputTooLong,

    /// <summary>بخش [عنوان] نیست یا خالی است.</summary>
    TitleMissing,

    /// <summary>مقدار [قالب] شناخته‌شده نیست (آرگومان: مقدار).</summary>
    FormatUnknown,

    // ---- هشدار
    /// <summary>بخش [قالب] نیست؛ «مقاله» فرض شد.</summary>
    FormatMissing,

    /// <summary>بخشی با نام ناشناخته (آرگومان: نام) نادیده گرفته شد.</summary>
    UnknownSection,

    /// <summary>بخشی دوبار آمده (آرگومان: نام)؛ اولی نگه داشته شد.</summary>
    DuplicateSection,

    /// <summary>[مدت] عدد معتبر نیست و نادیده گرفته شد.</summary>
    MinutesInvalid,

    /// <summary>نشانیِ یک منبع معتبر نیست و بدون نشانی ثبت شد (آرگومان: عنوان منبع).</summary>
    SourceUrlInvalid,

    /// <summary>یک سطر منبع عنوان نداشت و نادیده گرفته شد (آرگومان: سطر).</summary>
    SourceTitleMissing,

    /// <summary>رده‌ی سنی با این نام در سایت نیست و نادیده گرفته شد (آرگومان: نام).</summary>
    AgeGroupUnknown,

    /// <summary>سطح اثرگذاری با این نام در سایت نیست و نادیده گرفته شد (آرگومان: نام).</summary>
    ImpactUnknown,

    /// <summary>ساختن یک مورد تازه ناموفق بود و از آن گذشته شد (آرگومان: نام).</summary>
    CreateFailed,

    /// <summary>برای ساختن موضوع، برچسب یا شخصیتِ تازه دسترسی طبقه‌بندی لازم است؛ مورد وصل نشد (آرگومان: نام).</summary>
    CreateNotAllowed
}
