using System.Globalization;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// نمایش تاریخ شمسی (بخش ۳.۱۶ سند): تاریخ‌ها در دیتابیس UTC‌اند و در رابط به شمسی و با ارقام فارسی نشان داده می‌شوند.
/// زمان محلی ایران با اختلاف ثابت UTC+3:30 حساب می‌شود (ایران از ۱۴۰۱ ساعت تابستانی ندارد).
/// </summary>
public static class PersianDate
{
    private static readonly TimeSpan IranOffset = new(3, 30, 0);
    private static readonly PersianCalendar Calendar = new();

    /// <summary>تاریخ کوتاه شمسی مثل «۱۴۰۵/۰۹/۰۸» (ورودی UTC).</summary>
    public static string ToShortDate(DateTime utc)
    {
        var local = ToIranTime(utc);
        var text = string.Create(CultureInfo.InvariantCulture,
            $"{Calendar.GetYear(local):0000}/{Calendar.GetMonth(local):00}/{Calendar.GetDayOfMonth(local):00}");
        return ToPersianDigits(text);
    }

    /// <summary>تاریخ و ساعت شمسی مثل «۱۴۰۵/۰۹/۰۸ ۱۴:۳۰» (ورودی UTC).</summary>
    public static string ToShortDateTime(DateTime utc)
    {
        var local = ToIranTime(utc);
        return ToShortDate(utc) + " " + ToPersianDigits(local.ToString("HH:mm", CultureInfo.InvariantCulture));
    }

    public static string ToPersianDigits(string text)
    {
        var chars = text.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (chars[i] is >= '0' and <= '9') chars[i] = (char)('\u06F0' + (chars[i] - '0'));
        }

        return new string(chars);
    }

    private static DateTime ToIranTime(DateTime utc)
    {
        var asUtc = utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return asUtc.Add(IranOffset);
    }
}
