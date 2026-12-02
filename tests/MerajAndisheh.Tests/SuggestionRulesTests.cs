using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۲: قواعد پیشنهاد زنده (بخش ۳.۷): از ۲ نویسه، حداکثر ۸ پیشنهاد.</summary>
public class SuggestionRulesTests
{
    private static List<SearchSuggestion> Make(SuggestionKind kind, int count)
        => Enumerable.Range(1, count).Select(i => new SearchSuggestion(kind, $"{kind}{i}", i.ToString())).ToList();

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData(" ا ", false)]
    [InlineData("اب", true)]
    [InlineData("ab", true)]
    [InlineData("۱۲", true)]
    public void SuggestionsStartFromTwoCharacters(string? query, bool expected)
    {
        Assert.Equal(expected, SuggestionRules.IsLongEnough(query));
    }

    [Fact]
    public void Mix_NeverExceedsEight_AndCapsTopicsAndPeopleAtTwo()
    {
        var mixed = SuggestionRules.Mix(Make(SuggestionKind.Topic, 5), Make(SuggestionKind.Person, 5), Make(SuggestionKind.Content, 20));

        Assert.Equal(SuggestionRules.MaxItems, mixed.Count);
        Assert.Equal(2, mixed.Count(s => s.Kind == SuggestionKind.Topic));
        Assert.Equal(2, mixed.Count(s => s.Kind == SuggestionKind.Person));
        Assert.Equal(4, mixed.Count(s => s.Kind == SuggestionKind.Content));
    }

    [Fact]
    public void Mix_WithOnlyContent_FillsAllEightSlots()
    {
        var mixed = SuggestionRules.Mix([], [], Make(SuggestionKind.Content, 20));

        Assert.Equal(8, mixed.Count);
    }

    [Fact]
    public void Mix_OrdersTopicsThenPeopleThenContent()
    {
        var mixed = SuggestionRules.Mix(Make(SuggestionKind.Topic, 1), Make(SuggestionKind.Person, 1), Make(SuggestionKind.Content, 1));

        Assert.Equal(
            new[] { SuggestionKind.Topic, SuggestionKind.Person, SuggestionKind.Content },
            mixed.Select(s => s.Kind).ToArray());
    }
}
