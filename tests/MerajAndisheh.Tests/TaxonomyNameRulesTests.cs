using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>پاک‌سازی نام، شکل استاندارد برای تشخیص تکراری و سقف‌ها (مرحله‌ی ۸).</summary>
public class TaxonomyNameRulesTests
{
    [Theory]
    [InlineData("  تاریخ  ", "تاریخ")]
    [InlineData("اقتصاد    مقاومتی", "اقتصاد مقاومتی")]
    [InlineData("a\tb\n c", "a b c")]
    [InlineData("سواد\u0000 رسانه‌ای", "سواد رسانه‌ای")]   // کنترلی حذف، نیم‌فاصله می‌ماند
    public void Clean_TrimsAndCollapsesWhitespace_ButKeepsHalfSpace(string input, string expected)
    {
        Assert.Equal(expected, TaxonomyNameRules.Clean(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Clean_ReturnsEmptyForBlank(string? input)
    {
        Assert.Equal(string.Empty, TaxonomyNameRules.Clean(input));
    }

    [Fact]
    public void Canonical_TreatsArabicAndPersianLettersAsSame()
    {
        Assert.Equal(TaxonomyNameRules.Canonical("کتاب"), TaxonomyNameRules.Canonical("كتاب"));
        Assert.Equal(TaxonomyNameRules.Canonical("ایران"), TaxonomyNameRules.Canonical("ايران"));
    }

    [Fact]
    public void Canonical_IgnoresHalfSpaceAndSpace()
    {
        var withHalfSpace = TaxonomyNameRules.Canonical("می‌شود");

        Assert.Equal(withHalfSpace, TaxonomyNameRules.Canonical("میشود"));
        Assert.Equal(withHalfSpace, TaxonomyNameRules.Canonical("می شود"));
    }

    [Fact]
    public void Canonical_UnifiesDigitsCaseKashidaAndDiacritics()
    {
        Assert.Equal(TaxonomyNameRules.Canonical("جنگ ۱۲ روزه"), TaxonomyNameRules.Canonical("جنگ 12 روزه"));
        Assert.Equal(TaxonomyNameRules.Canonical("PDF"), TaxonomyNameRules.Canonical("pdf"));
        Assert.Equal(TaxonomyNameRules.Canonical("علم"), TaxonomyNameRules.Canonical("عـلـم"));
        Assert.Equal(TaxonomyNameRules.Canonical("علم"), TaxonomyNameRules.Canonical("عِلْم"));
    }

    [Fact]
    public void Canonical_KeepsDifferentWordsDifferent()
    {
        Assert.NotEqual(TaxonomyNameRules.Canonical("تاریخ"), TaxonomyNameRules.Canonical("رسانه"));
    }

    [Fact]
    public void ValidateName_ReportsEmptyAndTooLong_AndAcceptsTheLimit()
    {
        Assert.Equal(TaxonomyError.NameRequired, TaxonomyNameRules.ValidateName(string.Empty, 10));
        Assert.Equal(TaxonomyError.NameTooLong, TaxonomyNameRules.ValidateName(new string('ا', 11), 10));
        Assert.Null(TaxonomyNameRules.ValidateName(new string('ا', 10), 10));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(9999, true)]
    [InlineData(10000, false)]
    public void SortOrder_MustBeInRange(int value, bool valid)
    {
        Assert.Equal(valid, TaxonomyNameRules.IsValidSortOrder(value));
    }

    [Fact]
    public void Limits_MatchDatabaseColumns()
    {
        // هم‌اندازه‌ی ستون‌های جدول‌ها در پیکربندی EF (بخش ۶.۲)
        Assert.Equal(100, TaxonomyNameRules.TopicNameMaxLength);
        Assert.Equal(60, TaxonomyNameRules.TagNameMaxLength);
        Assert.Equal(100, TaxonomyNameRules.PersonNameMaxLength);
        Assert.Equal(1000, TaxonomyNameRules.PersonBioMaxLength);
        Assert.Equal(40, TaxonomyNameRules.ImpactLevelNameMaxLength);
        Assert.Equal(60, TaxonomyNameRules.AgeGroupNameMaxLength);
        Assert.Equal(50, TaxonomyNameRules.IconMaxLength);
    }
}
