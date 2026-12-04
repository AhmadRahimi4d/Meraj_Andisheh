using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۵: نام نمایشی و تأیید حذف حساب (قواعد خالص).</summary>
public class ProfileRulesTests
{
    [Theory]
    [InlineData("  سارا   رضایی ", "سارا رضایی")]
    [InlineData("علی", "علی")]
    [InlineData("a\tb", "a b")]
    public void DisplayName_IsTrimmedAndSpacesCollapsed(string input, string expected)
        => Assert.Equal(expected, ProfileRules.NormalizeDisplayName(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public void EmptyDisplayName_IsInvalid(string? input) => Assert.Null(ProfileRules.NormalizeDisplayName(input));

    [Fact]
    public void DisplayName_HasA60CharacterLimit()
    {
        Assert.NotNull(ProfileRules.NormalizeDisplayName(new string('م', 60)));
        Assert.Null(ProfileRules.NormalizeDisplayName(new string('م', 61)));
    }

    [Fact]
    public void DisplayName_WithControlCharacters_IsInvalid() => Assert.Null(ProfileRules.NormalizeDisplayName("ab\u0001c"));

    [Theory]
    [InlineData("سارا رضایی", "سارا رضایی", true)]
    [InlineData("  سارا   رضایی ", "سارا رضایی", true)]
    [InlineData("سارا", "سارا رضایی", false)]
    [InlineData("", "سارا رضایی", false)]
    [InlineData(null, "سارا رضایی", false)]
    [InlineData("سارا رضایی", null, false)]
    [InlineData("Sara", "sara", false)]
    public void DeletionConfirmation_NeedsTheExactDisplayName(string? typed, string? displayName, bool expected)
        => Assert.Equal(expected, ProfileRules.DeletionConfirmationMatches(typed, displayName));
}
