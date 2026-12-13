namespace MerajAndisheh.Core.Services;

/// <summary>
/// بازه‌ی آمار. FromDate خالی = «همه» (از ابتدا). ToDate آخرین روز بازه است (شامل‌شونده، به وقت تهران).
/// FromUtc و ToUtcExclusive مرزهای واقعی برای پرس‌وجوی رویدادهای UTC‌اند.
/// </summary>
public sealed record DashboardRange(
    string Kind,
    DateOnly? FromDate,
    DateOnly ToDate,
    DateTime? FromUtc,
    DateTime ToUtcExclusive);

/// <summary>دلیل رد شدن بازه‌ی دلخواه؛ کلید پیام: Panel.Dashboard.Error.{نام}.</summary>
public enum DashboardRangeError
{
    FromInvalid = 1,
    ToInvalid = 2,
    FromAfterTo = 3,
    TooLong = 4
}

/// <summary>نتیجه‌ی تحلیل بازه. اگر Error پر باشد، Range همان ۳۰ روز اخیرِ پیش‌فرض است.</summary>
public sealed record DashboardRangeResult(DashboardRange Range, DashboardRangeError? Error);
