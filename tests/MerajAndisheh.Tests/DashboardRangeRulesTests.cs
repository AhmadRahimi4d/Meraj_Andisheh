using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۹: بازه‌ی زمانی داشبورد (دکمه‌های آماده و بازه‌ی دلخواه شمسی).</summary>
public class DashboardRangeRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc); // تهران: ۱۰ دسامبر ۱۵:۳۰

    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    [Fact]
    public void SevenDays_IncludesToday()
    {
        var result = DashboardRangeRules.Resolve("7", null, null, Now);

        Assert.Null(result.Error);
        Assert.Equal(D(2026, 12, 4), result.Range.FromDate);
        Assert.Equal(D(2026, 12, 10), result.Range.ToDate);
        Assert.Equal(new DateTime(2026, 12, 3, 20, 30, 0, DateTimeKind.Utc), result.Range.FromUtc);
        Assert.Equal(new DateTime(2026, 12, 10, 20, 30, 0, DateTimeKind.Utc), result.Range.ToUtcExclusive);
    }

    [Theory]
    [InlineData("30", 30, "30")]
    [InlineData("90", 90, "90")]
    [InlineData(null, 30, "30")]
    [InlineData("", 30, "30")]
    [InlineData("weird", 30, "30")]
    public void PresetsAndTheDefault(string? preset, int days, string kind)
    {
        var result = DashboardRangeRules.Resolve(preset, null, null, Now);

        Assert.Null(result.Error);
        Assert.Equal(kind, result.Range.Kind);
        Assert.Equal(D(2026, 12, 10).AddDays(-(days - 1)), result.Range.FromDate);
    }

    [Fact]
    public void All_HasNoStart()
    {
        var range = DashboardRangeRules.Resolve("all", null, null, Now).Range;

        Assert.Null(range.FromDate);
        Assert.Null(range.FromUtc);
        Assert.Equal(D(2026, 12, 10), range.ToDate);
        Assert.Equal(new DateTime(2026, 12, 10, 20, 30, 0, DateTimeKind.Utc), range.ToUtcExclusive);
    }

    [Fact]
    public void ACustomRange_ReadsPersianDates()
    {
        var from = TehranCalendar.FormatShort(D(2026, 12, 1));
        var to = TehranCalendar.FormatShort(D(2026, 12, 8));

        var result = DashboardRangeRules.Resolve("custom", from, to, Now);

        Assert.Null(result.Error);
        Assert.Equal(DashboardRangeRules.Custom, result.Range.Kind);
        Assert.Equal(D(2026, 12, 1), result.Range.FromDate);
        Assert.Equal(D(2026, 12, 8), result.Range.ToDate);

        // بدون نام بازه ولی با تاریخ‌ها هم دلخواه است
        Assert.Equal(DashboardRangeRules.Custom, DashboardRangeRules.Resolve(null, from, to, Now).Range.Kind);
    }

    [Fact]
    public void ACustomRange_ReportsTheFirstProblem_AndFallsBackToThirtyDays()
    {
        var good = TehranCalendar.FormatShort(D(2026, 12, 1));
        var later = TehranCalendar.FormatShort(D(2026, 12, 8));

        Assert.Equal(DashboardRangeError.FromInvalid, DashboardRangeRules.Resolve("custom", "x", good, Now).Error);
        Assert.Equal(DashboardRangeError.FromInvalid, DashboardRangeRules.Resolve("custom", null, null, Now).Error);
        Assert.Equal(DashboardRangeError.ToInvalid, DashboardRangeRules.Resolve("custom", good, "x", Now).Error);
        Assert.Equal(DashboardRangeError.FromAfterTo, DashboardRangeRules.Resolve("custom", later, good, Now).Error);
        Assert.Equal(DashboardRangeError.TooLong,
            DashboardRangeRules.Resolve("custom", TehranCalendar.FormatShort(D(2024, 1, 1)), later, Now).Error);

        var failed = DashboardRangeRules.Resolve("custom", "x", good, Now);
        Assert.Equal("30", failed.Range.Kind);
        Assert.Equal(D(2026, 11, 11), failed.Range.FromDate);
    }

    [Fact]
    public void AFutureEndDate_IsClippedToToday_NotAnError()
    {
        var from = TehranCalendar.FormatShort(D(2026, 12, 1));
        var future = TehranCalendar.FormatShort(D(2027, 6, 1));

        var result = DashboardRangeRules.Resolve("custom", from, future, Now);

        Assert.Null(result.Error);
        Assert.Equal(D(2026, 12, 10), result.Range.ToDate);
    }

    [Fact]
    public void DailyDates_AreNewestFirst_NeverBeforeTheStart_AndAtMostThirtyOne()
    {
        var week = DashboardRangeRules.DailyDates(DashboardRangeRules.Resolve("7", null, null, Now).Range);
        Assert.Equal(7, week.Count);
        Assert.Equal(D(2026, 12, 10), week[0]);
        Assert.Equal(D(2026, 12, 4), week[^1]);

        Assert.Equal(31, DashboardRangeRules.DailyDates(DashboardRangeRules.Resolve("90", null, null, Now).Range).Count);
        Assert.Equal(31, DashboardRangeRules.DailyDates(DashboardRangeRules.Resolve("all", null, null, Now).Range).Count);
    }

    [Fact]
    public void WeekStarts_AreNewestFirst_OnlyOverlappingWeeks_AndAtMostTwelve()
    {
        // ۴ تا ۱۰ دسامبر: هفته‌ی ۵ تا ۱۱ و هفته‌ی ۲۸ نوامبر تا ۴ دسامبر
        var weeks = DashboardRangeRules.WeekStarts(DashboardRangeRules.Resolve("7", null, null, Now).Range);

        Assert.Equal(new[] { D(2026, 12, 5), D(2026, 11, 28) }, weeks.ToArray());
        Assert.All(weeks, w => Assert.Equal(DayOfWeek.Saturday, w.DayOfWeek));

        Assert.Equal(12, DashboardRangeRules.WeekStarts(DashboardRangeRules.Resolve("all", null, null, Now).Range).Count);
        Assert.Equal(12, DashboardRangeRules.WeekStarts(DashboardRangeRules.Resolve("90", null, null, Now).Range).Count);
    }
}
