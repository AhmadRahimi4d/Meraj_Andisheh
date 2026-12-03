using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۳: قاعده‌ی ۳۰ دقیقه‌ی شمارش بازدید (بخش ۳.۹).</summary>
public class ViewCountingRulesTests
{
    private static readonly DateTime T0 = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void FirstView_IsCounted() => Assert.True(ViewCountingRules.ShouldCount(null, T0));

    [Fact]
    public void ViewWithin30Minutes_IsNotCounted()
    {
        Assert.False(ViewCountingRules.ShouldCount(T0, T0.AddMinutes(15)));
        Assert.False(ViewCountingRules.ShouldCount(T0, T0.AddMinutes(29).AddSeconds(59)));
    }

    [Fact]
    public void ViewExactly30MinutesAfter_IsCounted() => Assert.True(ViewCountingRules.ShouldCount(T0, T0.AddMinutes(30)));

    [Fact]
    public void SpecExample_1000_1015_1040_CountsTwo()
    {
        // پنجره از آخرین بازدید «شمرده‌شده» شروع می‌شود، نه از آخرین بازدید
        DateTime? lastCounted = null;
        var counted = 0;

        foreach (var minutes in new[] { 0, 15, 40 })
        {
            var now = T0.AddMinutes(minutes);
            if (!ViewCountingRules.ShouldCount(lastCounted, now)) continue;

            counted++;
            lastCounted = now;
        }

        Assert.Equal(2, counted);
    }
}
