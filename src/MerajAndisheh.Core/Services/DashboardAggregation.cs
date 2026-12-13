namespace MerajAndisheh.Core.Services;

/// <summary>
/// تجمیع خالص آمار (مرحله‌ی ۱۹): هویت بازدیدکننده‌ی یکتا، میانگین، و جدول‌های روزانه و هفتگی به وقت تهران.
/// بازدیدکننده‌ی یکتا: UserId اگر وارد شده باشد، وگرنه VisitorId. مثال: ۳ نفر و ۱۰ بازدید ← میانگین ۳.۳.
/// </summary>
public static class DashboardAggregation
{
    /// <summary>هویت یکتا: «u»+شناسه‌ی کاربر یا «v»+شناسه‌ی بازدیدکننده (دو حالت هرگز با هم یکی نمی‌شوند).</summary>
    public static string IdentityOf(ViewSample sample)
        => sample.UserId is int userId ? "u" + userId : "v" + sample.VisitorId.ToString("N");

    /// <summary>میانگین بازدید هر نفر با یک رقم اعشار؛ بدون بازدیدکننده null.</summary>
    public static double? AverageViews(int views, int uniqueVisitors)
        => uniqueVisitors <= 0 ? null : Math.Round((double)views / uniqueVisitors, 1, MidpointRounding.AwayFromZero);

    /// <summary>ردیف هر روزِ داده‌شده (به همان ترتیب)، با صفرپرکردن روزهای بی‌آمار. downloadTimes زمان‌های UTC دانلودهای فایل است.</summary>
    public static IReadOnlyList<DashboardDayRow> BuildDays(
        IEnumerable<ViewSample> views, IEnumerable<DateTime> downloadTimes, IReadOnlyList<DateOnly> dates)
    {
        var viewsByDay = views.ToLookup(v => TehranCalendar.DateOf(v.OccurredAt));
        var downloadsByDay = downloadTimes.ToLookup(TehranCalendar.DateOf);

        return dates
            .Select(date =>
            {
                var dayViews = viewsByDay[date].ToList();
                return new DashboardDayRow(date, dayViews.Count, Unique(dayViews), downloadsByDay[date].Count());
            })
            .ToList();
    }

    /// <summary>ردیف هر هفته‌ی داده‌شده (شنبه‌ی هفته‌ها، به همان ترتیب)، با صفرپرکردن.</summary>
    public static IReadOnlyList<DashboardWeekRow> BuildWeeks(
        IEnumerable<ViewSample> views, IEnumerable<DateTime> downloadTimes, IReadOnlyList<DateOnly> weekStarts)
    {
        var viewsByWeek = views.ToLookup(v => TehranCalendar.WeekStart(TehranCalendar.DateOf(v.OccurredAt)));
        var downloadsByWeek = downloadTimes.ToLookup(t => TehranCalendar.WeekStart(TehranCalendar.DateOf(t)));

        return weekStarts
            .Select(start =>
            {
                var weekViews = viewsByWeek[start].ToList();
                return new DashboardWeekRow(start, start.AddDays(6), weekViews.Count, Unique(weekViews), downloadsByWeek[start].Count());
            })
            .ToList();
    }

    private static int Unique(IEnumerable<ViewSample> views) => views.Select(IdentityOf).Distinct().Count();
}
