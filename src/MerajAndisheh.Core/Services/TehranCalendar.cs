using System.Globalization;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// تقویم و ساعت تهران برای آمار (مرحله‌ی ۱۹): رویدادها در دیتابیس UTC‌اند ولی «روز» و «هفته» به وقت تهران است
/// (اختلاف ثابت UTC+3:30؛ ایران از ۱۴۰۱ ساعت تابستانی ندارد). هفته از شنبه شروع می‌شود.
/// ورودی شمسی با ارقام فارسی، عربی یا لاتین و جداکننده‌ی «/» یا «-» پذیرفته می‌شود.
/// </summary>
public static class TehranCalendar
{
    public static readonly TimeSpan Offset = new(3, 30, 0);

    private const int MinYear = 1300;
    private const int MaxYear = 1700;

    private static readonly PersianCalendar Persian = new();

    /// <summary>روز (به وقت تهران) یک لحظه‌ی UTC. مثال: ۲۰:۲۹ UTC هنوز همان روز و ۲۰:۳۰ UTC روز بعد است.</summary>
    public static DateOnly DateOf(DateTime utc) => DateOnly.FromDateTime(AsUtc(utc).Add(Offset));

    /// <summary>لحظه‌ی UTC آغاز یک روز تهران (۰۰:۰۰ به وقت تهران).</summary>
    public static DateTime StartOfDayUtc(DateOnly date)
        => DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue) - Offset, DateTimeKind.Utc);

    /// <summary>شنبه‌ی همان هفته (هفته‌ی ایرانی از شنبه تا جمعه). مثال: جمعه ← ۶ روز قبل؛ یکشنبه ← ۱ روز قبل.</summary>
    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 1) % 7));

    /// <summary>تاریخ شمسی مثل «۱۴۰۵/۰۹/۲۰» با ارقام فارسی.</summary>
    public static string FormatShort(DateOnly date)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);
        var text = string.Create(CultureInfo.InvariantCulture,
            $"{Persian.GetYear(local):0000}/{Persian.GetMonth(local):00}/{Persian.GetDayOfMonth(local):00}");
        return PersianDate.ToPersianDigits(text);
    }

    /// <summary>تاریخ شمسی نوشته‌شده را به تاریخ میلادیِ همان روز تبدیل می‌کند؛ ورودی نامعتبر (ماه ۱۳، روز ۳۱ مهر و ...) false.</summary>
    public static bool TryParse(string? text, out DateOnly date)
    {
        date = default;

        var normalized = DigitNormalizer.ToLatin(text ?? string.Empty).Trim().Replace('-', '/');
        var parts = normalized.Split('/');
        if (parts.Length != 3) return false;

        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var month)
            || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var day))
            return false;

        if (year is < MinYear or > MaxYear) return false;
        if (month is < 1 or > 12) return false;
        if (day < 1 || day > Persian.GetDaysInMonth(year, month)) return false;

        date = DateOnly.FromDateTime(Persian.ToDateTime(year, month, day, 0, 0, 0, 0));
        return true;
    }

    private static DateTime AsUtc(DateTime value)
        => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
