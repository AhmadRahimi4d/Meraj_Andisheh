namespace MerajAndisheh.Core.Services;

/// <summary>نتیجه‌ی ثبت بازدید.</summary>
public enum ViewTrackOutcome
{
    /// <summary>ربات؛ هیچ رویدادی ساخته نشد.</summary>
    IgnoredBot = 0,

    /// <summary>رویداد ثبت شد و شمرده شد (ViewCount یکی زیاد شد).</summary>
    Counted = 1,

    /// <summary>رویداد ثبت شد ولی داخل پنجره‌ی ۳۰ دقیقه بود و شمرده نشد.</summary>
    RecordedNotCounted = 2
}
