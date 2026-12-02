using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۱: انتخاب تم (رده‌ی سنی ← ?theme= فقط توسعه ← پیش‌فرض).</summary>
public class ThemeRulesTests
{
    [Theory]
    [InlineData("playful")]
    [InlineData("modern")]
    [InlineData("editorial")]
    public void ChosenAgeTheme_IsUsed(string themeKey)
    {
        Assert.Equal(themeKey, ThemeRules.Resolve(themeKey, null));
    }

    [Fact]
    public void ChosenAgeTheme_WinsOverDevelopmentOverride()
    {
        Assert.Equal("playful", ThemeRules.Resolve("playful", "modern"));
    }

    [Fact]
    public void DevelopmentOverride_IsUsed_WhenNoAgeGroupIsChosen()
    {
        Assert.Equal("modern", ThemeRules.Resolve(null, "modern"));
    }

    [Fact]
    public void InvalidDevelopmentOverride_FallsBackToDefault()
    {
        Assert.Equal(ThemeCatalog.Default, ThemeRules.Resolve(null, "neon"));
    }

    [Fact]
    public void NothingChosen_UsesDefaultTheme()
    {
        Assert.Equal(ThemeCatalog.Default, ThemeRules.Resolve(null, null));
    }

    [Fact]
    public void UnknownThemeKeyInDatabase_FallsBackToDefault()
    {
        Assert.Equal(ThemeCatalog.Default, ThemeRules.Resolve("neon", null));
    }
}
