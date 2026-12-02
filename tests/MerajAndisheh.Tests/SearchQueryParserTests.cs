using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۲: تبدیل عبارت جستجو به کلمه‌های نرمال (بخش ۳.۷).</summary>
public class SearchQueryParserTests
{
    [Fact]
    public void ArabicLettersAndDigits_AreNormalized()
    {
        var words = SearchQueryParser.Words("  كتاب   ١٢٣ ABC ");

        Assert.Equal(new[] { "کتاب", "123", "abc" }, words.ToArray());
    }

    [Fact]
    public void EmptyOrBlankQuery_HasNoWords()
    {
        Assert.Empty(SearchQueryParser.Words(null));
        Assert.Empty(SearchQueryParser.Words("   "));
    }

    [Fact]
    public void DuplicateWords_AreMerged()
    {
        Assert.Equal(new[] { "کتاب" }, SearchQueryParser.Words("کتاب كتاب کتاب").ToArray());
    }

    [Fact]
    public void WordCount_IsCapped()
    {
        var words = SearchQueryParser.Words("a1 a2 a3 a4 a5 a6 a7 a8 a9 a10");

        Assert.Equal(ContentSearchLimits.MaxWords, words.Count);
    }

    [Theory]
    [InlineData("میشود")]
    [InlineData("می شود")]
    [InlineData("می‌شود")]
    public void ThreeWritingsOfTheSameVerb_MatchTheSameNormalizedText(string query)
    {
        // متن ذخیره‌شده‌ی نرمال‌شده‌ی «می‌شود» (نیم‌فاصله حذف می‌شود)
        var stored = SearchTextNormalizer.Normalize("این کار می‌شود");

        Assert.True(SearchQueryParser.MatchesAll(stored, SearchQueryParser.Words(query)));
    }

    [Fact]
    public void EveryWordMustBePresent()
    {
        var stored = SearchTextNormalizer.Normalize("کتاب تازه");

        Assert.True(SearchQueryParser.MatchesAll(stored, SearchQueryParser.Words("کتاب تازه")));
        Assert.False(SearchQueryParser.MatchesAll(stored, SearchQueryParser.Words("کتاب نامعلوم")));
    }

    [Fact]
    public void NoWords_NeverMatch()
    {
        Assert.False(SearchQueryParser.MatchesAll("هر متنی", []));
    }
}
