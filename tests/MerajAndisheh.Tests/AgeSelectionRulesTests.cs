using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۱: تعیین رده‌ی سنی (پروفایل ← کوکی ← پیش‌فرض).</summary>
public class AgeSelectionRulesTests
{
    private static readonly AgeGroupOption Child = new(1, "child", "کودک", 7, 11, "playful", 1);
    private static readonly AgeGroupOption Teen = new(2, "teen", "نوجوان", 12, 15, "modern", 2);
    private static readonly AgeGroupOption Youth = new(3, "youth", "جوان", 16, 20, "modern", 3);
    private static readonly AgeGroupOption Adult = new(4, "adult", "بزرگسال", 21, null, "editorial", 4);
    private static readonly IReadOnlyList<AgeGroupOption> All = [Child, Teen, Youth, Adult];

    [Fact]
    public void NewVisitor_HasNotChosen_AndGetsAdultAsDefault()
    {
        var result = AgeSelectionRules.Resolve(null, null, All);

        Assert.False(result.HasChosen);
        Assert.Equal("adult", result.Group!.Key);
    }

    [Fact]
    public void CookieKey_IsUsed_WhenValid()
    {
        var result = AgeSelectionRules.Resolve(null, "child", All);

        Assert.True(result.HasChosen);
        Assert.Equal("child", result.Group!.Key);
    }

    [Fact]
    public void ProfileWinsOverCookie_AfterLogin()
    {
        // عضو با رده‌ی «جوان» در پروفایل، حتی با کوکی «کودک»، رده‌ی جوان می‌گیرد
        var result = AgeSelectionRules.Resolve(Youth.Id, "child", All);

        Assert.True(result.HasChosen);
        Assert.Equal("youth", result.Group!.Key);
    }

    [Fact]
    public void InvalidCookie_IsIgnored()
    {
        var result = AgeSelectionRules.Resolve(null, "hacker", All);

        Assert.False(result.HasChosen);
        Assert.Equal("adult", result.Group!.Key);
    }

    [Fact]
    public void ProfileGroupThatIsNoLongerActive_FallsBackToCookie()
    {
        IReadOnlyList<AgeGroupOption> withoutYouth = [Child, Teen, Adult];

        var result = AgeSelectionRules.Resolve(Youth.Id, "teen", withoutYouth);

        Assert.True(result.HasChosen);
        Assert.Equal("teen", result.Group!.Key);
    }

    [Fact]
    public void CookieKey_IgnoresCaseAndSpaces()
    {
        Assert.Equal("child", AgeSelectionRules.FindByKey("  CHILD ", All)!.Key);
    }

    [Fact]
    public void WithoutAnyActiveGroup_NothingIsChosen()
    {
        var result = AgeSelectionRules.Resolve(null, "child", []);

        Assert.False(result.HasChosen);
        Assert.Null(result.Group);
    }

    [Fact]
    public void DefaultGroup_WhenAdultIsInactive_IsTheLastActiveGroup()
    {
        IReadOnlyList<AgeGroupOption> withoutAdult = [Child, Teen, Youth];

        Assert.Equal("youth", AgeSelectionRules.DefaultGroup(withoutAdult)!.Key);
    }
}
