using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۸: قواعد خالص صفحه‌ی اصلی، صفحه‌های ثابت و جابه‌جایی ترتیب.</summary>
public class HomeRulesTests
{
    [Fact]
    public void TrendingWindowIsSevenDays()
    {
        Assert.Equal(7, HomeRules.TrendingDays);

        var now = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal(new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc), HomeRules.TrendingSince(now));
    }

    [Theory]
    [InlineData(null, 12)]
    [InlineData("", 12)]
    [InlineData("abc", 12)]
    [InlineData("-5", 12)]
    [InlineData("0", 1)]
    [InlineData("1", 1)]
    [InlineData("8", 8)]
    [InlineData("۸", 8)]
    [InlineData("24", 24)]
    [InlineData("100", 24)]
    public void ItemsPerShelf_FallsBackToTwelve_AndIsClampedToOneThroughTwentyFour(string? value, int expected)
        => Assert.Equal(expected, HomeRules.ItemsPerShelf(value));

    [Fact]
    public void SlideWithoutAgeGroups_IsForEveryone_AndWithAgeGroupsOnlyForThoseGroups()
    {
        Assert.True(HomeRules.IsSlideVisible([], 1));
        Assert.True(HomeRules.IsSlideVisible([], 0));
        Assert.True(HomeRules.IsSlideVisible([2], 2));
        Assert.False(HomeRules.IsSlideVisible([2], 1));
        Assert.False(HomeRules.IsSlideVisible([2], 0));

        // چند رده: هرکدام از آن‌ها کافی است
        Assert.True(HomeRules.IsSlideVisible([1, 2], 1));
        Assert.True(HomeRules.IsSlideVisible([1, 2], 2));
        Assert.False(HomeRules.IsSlideVisible([1, 2], 3));
    }

    [Theory]
    [InlineData("up", -1)]
    [InlineData("UP", -1)]
    [InlineData(" down ", 1)]
    [InlineData("Down", 1)]
    [InlineData("-1", 0)]
    [InlineData("1", 0)]
    [InlineData("", 0)]
    [InlineData(null, 0)]
    [InlineData("sideways", 0)]
    public void ParseDirection_OnlyKnowsUpAndDown_NeverNumbers(string? direction, int expected)
        => Assert.Equal(expected, ReorderRules.ParseDirection(direction));

    [Theory]
    [InlineData("/content")]
    [InlineData("/content?topic=3&sort=views")]
    [InlineData("/p/about")]
    [InlineData("https://example.com/a")]
    [InlineData("http://example.com")]
    public void NormalizeLink_AcceptsInternalPathsAndHttpLinks(string link)
    {
        var normalized = HomeRules.NormalizeLink(link, out var valid);

        Assert.True(valid);
        Assert.NotNull(normalized);
    }

    [Fact]
    public void NormalizeLink_KeepsAnInternalPathAsIs_AndNormalizesAbsoluteLinks()
    {
        Assert.Equal("/content?topic=3", HomeRules.NormalizeLink("  /content?topic=3 ", out _));
        Assert.Equal("https://example.com/", HomeRules.NormalizeLink("HTTPS://example.com", out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NormalizeLink_AnEmptyLinkIsAllowed(string? link)
    {
        Assert.Null(HomeRules.NormalizeLink(link, out var valid));
        Assert.True(valid);
    }

    [Theory]
    [InlineData("//evil.example.com")]
    [InlineData("/\\evil.example.com")]
    [InlineData("/a b")]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html;base64,AAAA")]
    [InlineData("ftp://example.com")]
    [InlineData("example.com")]
    [InlineData("content")]
    public void NormalizeLink_RejectsOpenRedirectsAndUnsafeSchemes(string link)
    {
        Assert.Null(HomeRules.NormalizeLink(link, out var valid));
        Assert.False(valid);
    }

    [Theory]
    [InlineData("about", true)]
    [InlineData("privacy-policy", true)]
    [InlineData("terms-2", true)]
    [InlineData("a", true)]
    [InlineData("", false)]
    [InlineData("-a", false)]
    [InlineData("a-", false)]
    [InlineData("a--b", false)]
    [InlineData("a b", false)]
    [InlineData("About", false)]
    [InlineData("درباره", false)]
    [InlineData("a/b", false)]
    [InlineData("a.b", false)]
    public void SlugFormat(string slug, bool valid)
        => Assert.Equal(valid, StaticPageRules.IsValidSlug(slug));

    [Fact]
    public void SlugLimitIsEighty_AndCleanSlugTrimsAndLowercases()
    {
        Assert.True(StaticPageRules.IsValidSlug(new string('a', 80)));
        Assert.False(StaticPageRules.IsValidSlug(new string('a', 81)));
        Assert.Equal("about-us", StaticPageRules.CleanSlug("  About-US "));
        Assert.Equal(string.Empty, StaticPageRules.CleanSlug(null));
    }

    [Fact]
    public void Reorder_MovesOneStep_AndRefusesImpossibleMoves()
    {
        Assert.Equal(new[] { 2, 1, 3 }, ReorderRules.Move([1, 2, 3], 2, -1));
        Assert.Equal(new[] { 1, 3, 2 }, ReorderRules.Move([1, 2, 3], 2, 1));
        Assert.Equal(new[] { 1, 3, 2 }, ReorderRules.Move([1, 2, 3], 2, 5));

        Assert.Null(ReorderRules.Move([1, 2, 3], 1, -1)); // اولی بالاتر نمی‌رود
        Assert.Null(ReorderRules.Move([1, 2, 3], 3, 1)); // آخری پایین‌تر نمی‌رود
        Assert.Null(ReorderRules.Move([1, 2, 3], 9, 1)); // ناموجود
        Assert.Null(ReorderRules.Move([1, 2, 3], 2, 0)); // بدون جهت
    }
}
