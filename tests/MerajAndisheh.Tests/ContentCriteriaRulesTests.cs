using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۲: پاک‌سازی Query String و ساخت نشانی صفحه.</summary>
public class ContentCriteriaRulesTests
{
    private static ContentSearchCriteria Clean(
        string? q = null, int[]? topics = null, int[]? tags = null, int[]? people = null,
        int[]? formats = null, int[]? impacts = null, int[]? ages = null, string? sort = null, int? page = null)
        => ContentCriteriaRules.Clean(q, topics, tags, people, formats, impacts, ages, sort, page);

    [Fact]
    public void Query_IsTrimmedAndCollapsed()
    {
        Assert.Equal("کتاب تازه", Clean(q: "   کتاب    تازه  ").Query);
    }

    [Fact]
    public void Query_IsCappedAtMaxLength()
    {
        var clean = Clean(q: new string('a', 500)).Query;

        Assert.Equal(ContentSearchLimits.MaxQueryLength, clean.Length);
    }

    [Fact]
    public void Ids_AreDistinct_Positive_AndCapped()
    {
        var clean = Clean(topics: new[] { 3, 3, 0, -1, 5 });
        Assert.Equal(new[] { 3, 5 }, clean.TopicIds.ToArray());

        var many = Clean(tags: Enumerable.Range(1, 200).ToArray());
        Assert.Equal(ContentSearchLimits.MaxIdsPerFilter, many.TagIds.Count);
    }

    [Fact]
    public void Formats_KeepOnlyDefinedValues()
    {
        var clean = Clean(formats: new[] { 0, 1, 3, 3, 99, 1000, -2 });

        Assert.Equal(new[] { ContentFormat.Video, ContentFormat.Article }, clean.Formats.ToArray());
    }

    [Theory]
    [InlineData(null, ContentSortOrder.Newest)]
    [InlineData("", ContentSortOrder.Newest)]
    [InlineData("junk", ContentSortOrder.Newest)]
    [InlineData("views", ContentSortOrder.MostViewed)]
    [InlineData("LIKES", ContentSortOrder.MostLiked)]
    public void Sort_IsParsedSafely(string? token, ContentSortOrder expected)
    {
        Assert.Equal(expected, Clean(sort: token).Sort);
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(7, 7)]
    [InlineData(999999, ContentSearchLimits.MaxPage)]
    public void Page_IsClamped(int? page, int expected)
    {
        Assert.Equal(expected, Clean(page: page).Page);
    }

    [Fact]
    public void Restrict_KeepsOnlyKnownIds()
    {
        var criteria = Clean(topics: new[] { 1, 2, 9 }, tags: new[] { 5, 6 }, people: new[] { 7 }, impacts: new[] { 1, 8 }, ages: new[] { 3, 4 });

        var restricted = ContentCriteriaRules.Restrict(
            criteria,
            new HashSet<int> { 1, 2 },
            new HashSet<int> { 6 },
            new HashSet<int>(),
            new HashSet<int> { 1 },
            new HashSet<int> { 4 });

        Assert.Equal(new[] { 1, 2 }, restricted.TopicIds.ToArray());
        Assert.Equal(new[] { 6 }, restricted.TagIds.ToArray());
        Assert.Empty(restricted.PersonIds);
        Assert.Equal(new[] { 1 }, restricted.ImpactLevelIds.ToArray());
        Assert.Equal(new[] { 4 }, restricted.AgeGroupIds.ToArray());
    }

    [Fact]
    public void EmptyCriteria_HasEmptyQueryString_AndNoFilter()
    {
        Assert.Equal(string.Empty, ContentSearchCriteria.Empty.ToQueryString());
        Assert.False(ContentSearchCriteria.Empty.HasAnyFilter);
    }

    [Fact]
    public void QueryString_ListsFiltersInAFixedOrder_AndOmitsDefaults()
    {
        var criteria = Clean(topics: new[] { 1, 2 }, formats: new[] { 1 }, sort: "views", page: 3);

        Assert.Equal("?topic=1&topic=2&format=1&sort=views&page=3", criteria.ToQueryString());
    }

    [Fact]
    public void QueryString_EscapesPersianQuery_AndRoundTrips()
    {
        var criteria = Clean(q: "تاریخ معاصر");

        var qs = criteria.ToQueryString();

        Assert.StartsWith("?q=", qs);
        Assert.DoesNotContain(" ", qs);
        Assert.Equal("تاریخ معاصر", Uri.UnescapeDataString(qs["?q=".Length..]));
    }

    [Fact]
    public void RemovingAFilter_ResetsThePage_AndKeepsTheRest()
    {
        var criteria = Clean(topics: new[] { 1, 2 }, tags: new[] { 4 }, page: 5);

        var without = criteria.WithoutTopic(1);

        Assert.Equal(new[] { 2 }, without.TopicIds.ToArray());
        Assert.Equal(new[] { 4 }, without.TagIds.ToArray());
        Assert.Equal(1, without.Page);
    }

    [Fact]
    public void WithPage_NeverGoesBelowOne()
    {
        Assert.Equal(1, ContentSearchCriteria.Empty.WithPage(-3).Page);
    }
}
