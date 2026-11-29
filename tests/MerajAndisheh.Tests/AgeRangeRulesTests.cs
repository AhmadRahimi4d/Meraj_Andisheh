using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>بازه‌ی سنی رده‌ها (بخش ۳.۱ و معیار مرحله‌ی ۸: تغییر بازه‌ی کودک از ۷–۱۱ به ۶–۱۱).</summary>
public class AgeRangeRulesTests
{
    // مقادیر پیش‌فرض: کودک ۷–۱۱، نوجوان ۱۲–۱۵، جوان ۱۶–۲۰، بزرگسال ۲۱ به بالا
    private static readonly AgeRange[] Defaults =
    [
        new(1, 7, 11),
        new(2, 12, 15),
        new(3, 16, 20),
        new(4, 21, null),
    ];

    [Fact]
    public void ChildFrom7To11To6To11_IsAllowed()
    {
        Assert.Null(AgeRangeRules.Validate(1, 6, 11, Defaults));
    }

    [Fact]
    public void UnchangedRange_IsAllowed()
    {
        foreach (var range in Defaults)
        {
            Assert.Null(AgeRangeRules.Validate(range.Id, range.MinAge, range.MaxAge, Defaults));
        }
    }

    [Theory]
    [InlineData(1, 7, 12)]     // کودک تا ۱۲ با شروع نوجوان هم‌پوشانی دارد
    [InlineData(2, 11, 15)]    // نوجوان از ۱۱ با کودک
    [InlineData(4, 18, null)]  // بزرگسال بدون سقف از ۱۸ با جوان
    [InlineData(2, 12, null)]  // نوجوان بدون سقف با جوان و بزرگسال
    public void OverlappingRanges_AreRejected(int id, int min, int? max)
    {
        Assert.Equal(TaxonomyError.AgeOverlap, AgeRangeRules.Validate(id, min, max, Defaults));
    }

    [Theory]
    [InlineData(3, 17, 20)]    // شکاف مجاز است (۱۶ بی‌رده می‌ماند)
    [InlineData(4, 21, 30)]    // بزرگسال با سقف
    [InlineData(1, 1, 11)]
    public void GapsAndNonOverlappingRanges_AreAllowed(int id, int min, int? max)
    {
        Assert.Null(AgeRangeRules.Validate(id, min, max, Defaults));
    }

    [Theory]
    [InlineData(0, 11)]
    [InlineData(-3, 11)]
    [InlineData(121, null)]
    public void MinAge_MustBeBetween1And120(int min, int? max)
    {
        Assert.Equal(TaxonomyError.AgeMinInvalid, AgeRangeRules.Validate(1, min, max, Defaults));
    }

    [Theory]
    [InlineData(7, 6)]         // سقف کمتر از شروع
    [InlineData(7, 121)]
    public void MaxAge_MustNotBeBelowMin_NorAbove120(int min, int max)
    {
        Assert.Equal(TaxonomyError.AgeMaxInvalid, AgeRangeRules.Validate(1, min, max, Defaults));
    }

    [Fact]
    public void OpenEnded_IsOnlyPossibleForTheLastGroup()
    {
        // کودک بدون سقف با همه‌ی بالاتری‌ها هم‌پوشانی دارد
        Assert.Equal(TaxonomyError.AgeOverlap, AgeRangeRules.Validate(1, 7, null, Defaults));
        Assert.Null(AgeRangeRules.Validate(4, 21, null, Defaults));
    }
}
