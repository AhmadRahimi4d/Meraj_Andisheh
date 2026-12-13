namespace MerajAndisheh.Core.Services;

/// <summary>خلاصه‌ی آمار بازه. AverageViewsPerVisitor خالی یعنی بازدیدکننده‌ای نبوده (تقسیم بر صفر نیست).</summary>
public sealed record DashboardSummary(int UniqueVisitors, int Views, double? AverageViewsPerVisitor, int FileDownloads, int StoriesCreated);

public sealed record DashboardDayRow(DateOnly Date, int Views, int UniqueVisitors, int Downloads);

public sealed record DashboardWeekRow(DateOnly StartDate, DateOnly EndDate, int Views, int UniqueVisitors, int Downloads);

/// <summary>یک ردیف فهرست برتر. Slug فقط برای محتوای منتشرشده پر است (برای لینک).</summary>
public sealed record DashboardTopItem(int ContentId, string Title, string? Slug, int Count);

public sealed record DashboardData(
    DashboardRange Range,
    DashboardSummary Summary,
    IReadOnlyList<DashboardDayRow> Days,
    IReadOnlyList<DashboardWeekRow> Weeks,
    IReadOnlyList<DashboardTopItem> TopViewed,
    IReadOnlyList<DashboardTopItem> TopDownloaded);

/// <summary>نمونه‌ی یک بازدید شمرده‌شده برای تجمیع روزانه و هفتگی.</summary>
public sealed record ViewSample(DateTime OccurredAt, int? UserId, Guid VisitorId);
