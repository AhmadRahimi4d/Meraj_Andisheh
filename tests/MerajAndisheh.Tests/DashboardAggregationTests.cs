using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۹: تجمیع خالص آمار (هویت یکتا، میانگین، جدول روزانه و هفتگی به وقت تهران).</summary>
public class DashboardAggregationTests
{
    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    private static DateTime Utc(int y, int m, int d, int h, int min, int s = 0) => new(y, m, d, h, min, s, DateTimeKind.Utc);

    [Fact]
    public void SpecExample_ThreeVisitorsAndTenViews_AverageThreePointThree()
    {
        Assert.Equal(3.3, DashboardAggregation.AverageViews(10, 3));
        Assert.Equal(2.5, DashboardAggregation.AverageViews(5, 2));
        Assert.Equal(1.0, DashboardAggregation.AverageViews(4, 4));
        Assert.Null(DashboardAggregation.AverageViews(0, 0));
        Assert.Null(DashboardAggregation.AverageViews(5, 0));
    }

    [Fact]
    public void Identity_IsTheUserWhenSignedIn_OtherwiseTheVisitor()
    {
        var visitor = Guid.NewGuid();

        var anonymous = DashboardAggregation.IdentityOf(new ViewSample(Utc(2026, 12, 1, 0, 0), null, visitor));
        var signedIn = DashboardAggregation.IdentityOf(new ViewSample(Utc(2026, 12, 1, 0, 0), 7, visitor));
        var sameUserOtherBrowser = DashboardAggregation.IdentityOf(new ViewSample(Utc(2026, 12, 1, 0, 0), 7, Guid.NewGuid()));

        Assert.Equal(signedIn, sameUserOtherBrowser);
        Assert.NotEqual(anonymous, signedIn);
    }

    [Fact]
    public void Days_AreZeroFilled_InTheGivenOrder_WithUniqueVisitorsPerDay()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var views = new[]
        {
            new ViewSample(Utc(2026, 12, 10, 5, 0), null, a),
            new ViewSample(Utc(2026, 12, 10, 6, 0), null, a),
            new ViewSample(Utc(2026, 12, 10, 7, 0), null, b),
            new ViewSample(Utc(2026, 12, 10, 8, 0), 7, Guid.NewGuid()),
            new ViewSample(Utc(2026, 12, 10, 9, 0), 7, Guid.NewGuid())
        };

        var rows = DashboardAggregation.BuildDays(views, [Utc(2026, 12, 10, 1, 0)], [D(2026, 12, 10), D(2026, 12, 9), D(2026, 12, 8)]);

        Assert.Equal(new[] { D(2026, 12, 10), D(2026, 12, 9), D(2026, 12, 8) }, rows.Select(r => r.Date).ToArray());
        Assert.Equal(new DashboardDayRow(D(2026, 12, 10), 5, 3, 1), rows[0]); // a، b و کاربر ۷
        Assert.Equal(new DashboardDayRow(D(2026, 12, 9), 0, 0, 0), rows[1]);
        Assert.Equal(new DashboardDayRow(D(2026, 12, 8), 0, 0, 0), rows[2]);
    }

    [Fact]
    public void Days_BreakAtTehranMidnight_NotUtcMidnight()
    {
        var visitor = Guid.NewGuid();
        var views = new[]
        {
            new ViewSample(Utc(2026, 12, 9, 20, 29, 59), null, visitor), // هنوز ۹ ام تهران
            new ViewSample(Utc(2026, 12, 9, 20, 30, 0), null, visitor) // ۱۰ ام تهران
        };

        var rows = DashboardAggregation.BuildDays(views, [], [D(2026, 12, 10), D(2026, 12, 9)]);

        Assert.Equal(1, rows[0].Views);
        Assert.Equal(1, rows[1].Views);
    }

    [Fact]
    public void Weeks_GroupFromSaturday_AndAreZeroFilled()
    {
        var visitor = Guid.NewGuid();
        var views = new[]
        {
            new ViewSample(Utc(2026, 12, 5, 12, 0), null, visitor), // شنبه ۵ ام
            new ViewSample(Utc(2026, 12, 11, 12, 0), null, visitor), // جمعه ۱۱ ام: همان هفته
            new ViewSample(Utc(2026, 12, 12, 12, 0), null, Guid.NewGuid()), // شنبه ۱۲ ام: هفته‌ی بعد
            new ViewSample(Utc(2026, 12, 4, 12, 0), null, Guid.NewGuid()) // پنجشنبه ۴ ام: هفته‌ی قبل
        };

        var rows = DashboardAggregation.BuildWeeks(views, [Utc(2026, 12, 7, 12, 0)], [D(2026, 12, 12), D(2026, 12, 5), D(2026, 11, 28), D(2026, 11, 21)]);

        Assert.Equal(new DashboardWeekRow(D(2026, 12, 12), D(2026, 12, 18), 1, 1, 0), rows[0]);
        Assert.Equal(new DashboardWeekRow(D(2026, 12, 5), D(2026, 12, 11), 2, 1, 1), rows[1]);
        Assert.Equal(new DashboardWeekRow(D(2026, 11, 28), D(2026, 12, 4), 1, 1, 0), rows[2]);
        Assert.Equal(new DashboardWeekRow(D(2026, 11, 21), D(2026, 11, 27), 0, 0, 0), rows[3]);
    }
}
