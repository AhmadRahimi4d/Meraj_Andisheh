namespace MerajAndisheh.Core.Domain;

/// <summary>سقف‌های طولی محتوا (قواعد ۳.۳ و مدل داده ۶.۳).</summary>
public static class ContentLimits
{
    public const int TitleMaxLength = 200;
    public const int SummaryMaxLength = 600;
    public const int SlugMaxLength = 220;

    /// <summary>حداکثر طول عنوان منبع (ContentSource.Title).</summary>
    public const int SourceTitleMaxLength = 300;

    /// <summary>حداکثر طول نشانی منبع یا لینک خارجی (ContentSource.Url و ContentFile.ExternalUrl).</summary>
    public const int UrlMaxLength = 1000;

    /// <summary>حداکثر طول توضیح منبع (ContentSource.Note).</summary>
    public const int SourceNoteMaxLength = 500;

    /// <summary>سقف منطقی طول متن مقاله (نویسه‌ی HTML)، برای جلوگیری از ثبت حجم بی‌دلیل.</summary>
    public const int BodyMaxLength = 500_000;

    /// <summary>سقف مدت مطالعه یا تماشا (دقیقه).</summary>
    public const int ReadWatchMaxMinutes = 10_000;
}
