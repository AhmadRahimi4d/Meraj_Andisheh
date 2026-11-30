using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>نرمال‌سازی متن فارسی برای جستجو (جدول بخش ۳.۷ سند).</summary>
public class SearchTextNormalizerTests
{
    [Fact]
    public void ArabicLetters_BecomePersian()
    {
        Assert.Equal("کتاب", SearchTextNormalizer.Normalize("كتاب"));
        Assert.Equal("ایران", SearchTextNormalizer.Normalize("ايران"));
    }

    [Fact]
    public void PersianAndArabicDigits_BecomeLatin()
    {
        Assert.Equal("123", SearchTextNormalizer.Normalize("۱۲۳"));
        Assert.Equal("123", SearchTextNormalizer.Normalize("١٢٣"));
        Assert.Equal("جنگ 12 روزه", SearchTextNormalizer.Normalize("جنگ ۱۲ روزه"));
    }

    [Fact]
    public void KashidaAndDiacritics_AreRemoved()
    {
        Assert.Equal("علم", SearchTextNormalizer.Normalize("عـلـم"));
        Assert.Equal("علم", SearchTextNormalizer.Normalize("عِلْم"));
    }

    [Fact]
    public void HalfSpace_IsRemoved_SoMishavadEqualsMishavad()
    {
        Assert.Equal(SearchTextNormalizer.Normalize("میشود"), SearchTextNormalizer.Normalize("می‌شود"));
    }

    [Fact]
    public void LatinLetters_AreLowercased()
    {
        Assert.Equal("pdf", SearchTextNormalizer.Normalize("PDF"));
    }

    [Fact]
    public void Whitespace_IsCollapsedAndTrimmed()
    {
        Assert.Equal("اقتصاد مقاومتی", SearchTextNormalizer.Normalize("  اقتصاد \t\n  مقاومتی  "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_GivesEmpty(string? input)
    {
        Assert.Equal(string.Empty, SearchTextNormalizer.Normalize(input));
    }

    [Fact]
    public void SameQueryInAnyWriting_GivesTheSameResult()
    {
        var a = SearchTextNormalizer.Normalize("كتاب ۱۲ می‌شود");
        var b = SearchTextNormalizer.Normalize("کتاب 12 میشود");

        Assert.Equal(a, b);
    }

    [Fact]
    public void Build_JoinsPartsAndSkipsBlanks()
    {
        var text = SearchTextNormalizer.Build(["عنوان", null, "  ", "كتاب"]);

        Assert.Equal("عنوان کتاب", text);
    }
}
