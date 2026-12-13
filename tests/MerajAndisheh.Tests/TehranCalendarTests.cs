using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۹: روز، هفته و تاریخ شمسی به وقت تهران.</summary>
public class TehranCalendarTests
{
    [Fact]
    public void ADayEndsAtTwentyThirtyUtc_BecauseTehranIsUtcPlusThreeThirty()
    {
        Assert.Equal(new DateOnly(2026, 12, 9), TehranCalendar.DateOf(new DateTime(2026, 12, 9, 20, 29, 59, DateTimeKind.Utc)));
        Assert.Equal(new DateOnly(2026, 12, 10), TehranCalendar.DateOf(new DateTime(2026, 12, 9, 20, 30, 0, DateTimeKind.Utc)));
        Assert.Equal(new DateOnly(2026, 12, 10), TehranCalendar.DateOf(new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void StartOfDayUtc_IsTheTehranMidnight_AndRoundTripsWithDateOf()
    {
        var start = TehranCalendar.StartOfDayUtc(new DateOnly(2026, 12, 10));

        Assert.Equal(new DateTime(2026, 12, 9, 20, 30, 0, DateTimeKind.Utc), start);
        Assert.Equal(DateTimeKind.Utc, start.Kind);
        Assert.Equal(new DateOnly(2026, 12, 10), TehranCalendar.DateOf(start));
        Assert.Equal(new DateOnly(2026, 12, 9), TehranCalendar.DateOf(start.AddTicks(-1)));
    }

    [Theory]
    [InlineData(2026, 12, 12, 2026, 12, 12)] // شنبه
    [InlineData(2026, 12, 13, 2026, 12, 12)] // یکشنبه
    [InlineData(2026, 12, 10, 2026, 12, 5)] // پنجشنبه
    [InlineData(2026, 12, 11, 2026, 12, 5)] // جمعه: آخرین روز هفته
    [InlineData(2026, 12, 5, 2026, 12, 5)] // شنبه
    public void TheWeekStartsOnSaturday(int y, int m, int d, int wy, int wm, int wd)
    {
        var start = TehranCalendar.WeekStart(new DateOnly(y, m, d));

        Assert.Equal(new DateOnly(wy, wm, wd), start);
        Assert.Equal(DayOfWeek.Saturday, start.DayOfWeek);
    }

    [Fact]
    public void FormatShort_UsesPersianDigits()
    {
        var text = TehranCalendar.FormatShort(new DateOnly(2026, 12, 11));

        Assert.Matches("^[۰-۹]{4}/[۰-۹]{2}/[۰-۹]{2}$", text);
    }

    [Fact]
    public void ParseAndFormat_RoundTripForEveryDayOfThreeYears()
    {
        for (var date = new DateOnly(2025, 1, 1); date < new DateOnly(2028, 1, 1); date = date.AddDays(1))
        {
            Assert.True(TehranCalendar.TryParse(TehranCalendar.FormatShort(date), out var parsed), TehranCalendar.FormatShort(date));
            Assert.Equal(date, parsed);
        }
    }

    [Theory]
    [InlineData("1405/09/20")]
    [InlineData("۱۴۰۵/۰۹/۲۰")]
    [InlineData("١٤٠٥/٠٩/٢٠")]
    [InlineData("1405-9-20")]
    [InlineData("  1405/9/20 ")]
    public void Parse_AcceptsPersianArabicAndLatinDigits_AndEitherSeparator(string text)
    {
        Assert.True(TehranCalendar.TryParse(text, out var date));
        Assert.True(TehranCalendar.TryParse("1405/09/20", out var expected));
        Assert.Equal(expected, date);
    }

    [Theory]
    [InlineData("1405/13/01")]
    [InlineData("1405/00/10")]
    [InlineData("1405/01/00")]
    [InlineData("1405/02/32")]
    [InlineData("1405/07/31")] // مهر ۳۰ روز است
    [InlineData("1200/01/01")]
    [InlineData("1405/09")]
    [InlineData("1405/09/20/1")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData(null)]
    public void Parse_RejectsInvalidDates(string? text)
        => Assert.False(TehranCalendar.TryParse(text, out _));
}
