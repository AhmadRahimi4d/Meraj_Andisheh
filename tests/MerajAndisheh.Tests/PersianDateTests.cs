using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>تاریخ‌ها در دیتابیس UTC‌اند و در رابط به شمسی با ارقام فارسی نشان داده می‌شوند (بخش ۳.۱۶).</summary>
public class PersianDateTests
{
    [Fact]
    public void KnownDate_ConvertsToJalali()
    {
        // ۱ فروردین ۱۴۰۴ = ۲۱ مارس ۲۰۲۵
        var utc = new DateTime(2025, 3, 21, 12, 0, 0, DateTimeKind.Utc);

        Assert.Equal("۱۴۰۴/۰۱/۰۱", PersianDate.ToShortDate(utc));
    }

    [Fact]
    public void LateEveningUtc_RollsToNextDayInIran()
    {
        // ۲۰:۳۰ UTC همان روز ۰۰:۰۰ بامداد روز بعد در ایران (UTC+3:30) است
        var utc = new DateTime(2025, 3, 21, 20, 30, 0, DateTimeKind.Utc);

        Assert.Equal("۱۴۰۴/۰۱/۰۲", PersianDate.ToShortDate(utc));
        Assert.Equal("۱۴۰۴/۰۱/۰۲ ۰۰:۰۰", PersianDate.ToShortDateTime(utc));
    }

    [Fact]
    public void Digits_AreConvertedToPersian()
    {
        Assert.Equal("۱۲۳/۴۵", PersianDate.ToPersianDigits("123/45"));
    }
}
