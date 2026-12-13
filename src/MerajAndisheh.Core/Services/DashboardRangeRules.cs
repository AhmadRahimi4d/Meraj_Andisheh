namespace MerajAndisheh.Core.Services;

/// <summary>
/// قواعد خالص بازه‌ی زمانی داشبورد (مرحله‌ی ۱۹): دکمه‌های آماده (۷، ۳۰، ۹۰ روز اخیر و همه) و بازه‌ی دلخواه با تاریخ شمسی.
/// امروز همیشه جزو بازه است. مثال: امروز ۱۰ ام و بازه‌ی ۷ روزه ← از ۴ ام تا ۱۰ ام.
/// </summary>
public static class DashboardRangeRules
{
    public const string Days7 = "7";
    public const string Days30 = "30";
    public const string Days90 = "90";
    public const string All = "all";
    public const string Custom = "custom";

    public const int DefaultDays = 30;

    /// <summary>سقف طول بازه‌ی دلخواه (روز).</summary>
    public const int CustomMaxDays = 400;

    /// <summary>حداکثر ردیف جدول روزانه (روزهای آخر بازه).</summary>
    public const int DailyRowsMax = 31;

    /// <summary>حداکثر ردیف جدول هفتگی (هفته‌های آخر بازه).</summary>
    public const int WeeklyRowsMax = 12;

    public static DashboardRangeResult Resolve(string? preset, string? from, string? to, DateTime utcNow)
    {
        var today = TehranCalendar.DateOf(utcNow);
        var key = preset?.Trim().ToLowerInvariant();

        if (key == All) return new DashboardRangeResult(Build(All, null, today), null);

        var hasCustomInput = !string.IsNullOrWhiteSpace(from) || !string.IsNullOrWhiteSpace(to);
        if (key == Custom || (key is null or "" && hasCustomInput))
        {
            if (!TehranCalendar.TryParse(from, out var fromDate)) return Fallback(today, DashboardRangeError.FromInvalid);
            if (!TehranCalendar.TryParse(to, out var toDate)) return Fallback(today, DashboardRangeError.ToInvalid);
            if (fromDate > toDate) return Fallback(today, DashboardRangeError.FromAfterTo);

            // تاریخ آینده تا امروز بریده می‌شود (خطا نیست)
            if (toDate > today) toDate = today;
            if (fromDate > toDate) fromDate = toDate;

            if (toDate.DayNumber - fromDate.DayNumber + 1 > CustomMaxDays) return Fallback(today, DashboardRangeError.TooLong);

            return new DashboardRangeResult(Build(Custom, fromDate, toDate), null);
        }

        var days = key switch
        {
            Days7 => 7,
            Days90 => 90,
            _ => DefaultDays
        };

        var kind = key switch { Days7 => Days7, Days90 => Days90, _ => Days30 };
        return new DashboardRangeResult(Build(kind, today.AddDays(-(days - 1)), today), null);
    }

    /// <summary>روزهای جدول روزانه: از آخرین روز بازه به عقب، حداکثر ۳۱ روز و هرگز پیش از شروع بازه؛ جدیدترین اول.</summary>
    public static IReadOnlyList<DateOnly> DailyDates(DashboardRange range)
    {
        var dates = new List<DateOnly>();
        for (var i = 0; i < DailyRowsMax; i++)
        {
            var date = range.ToDate.AddDays(-i);
            if (range.FromDate is DateOnly from && date < from) break;
            dates.Add(date);
        }

        return dates;
    }

    /// <summary>
    /// شنبه‌ی هفته‌های جدول هفتگی: از هفته‌ی آخر بازه به عقب، حداکثر ۱۲ هفته و فقط هفته‌هایی که با بازه هم‌پوشانی دارند؛ جدیدترین اول.
    /// </summary>
    public static IReadOnlyList<DateOnly> WeekStarts(DashboardRange range)
    {
        var lastWeek = TehranCalendar.WeekStart(range.ToDate);
        var starts = new List<DateOnly>();

        for (var i = 0; i < WeeklyRowsMax; i++)
        {
            var start = lastWeek.AddDays(-7 * i);
            if (range.FromDate is DateOnly from && start.AddDays(6) < from) break;
            starts.Add(start);
        }

        return starts;
    }

    private static DashboardRangeResult Fallback(DateOnly today, DashboardRangeError error)
        => new(Build(Days30, today.AddDays(-(DefaultDays - 1)), today), error);

    private static DashboardRange Build(string kind, DateOnly? fromDate, DateOnly toDate)
        => new(
            kind,
            fromDate,
            toDate,
            fromDate is DateOnly from ? TehranCalendar.StartOfDayUtc(from) : null,
            TehranCalendar.StartOfDayUtc(toDate.AddDays(1)));
}
