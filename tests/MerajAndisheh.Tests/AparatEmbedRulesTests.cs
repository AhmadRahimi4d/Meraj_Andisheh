using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۳: تعبیه‌ی آپارات فقط با فهرست سفید (بخش ۳.۴).</summary>
public class AparatEmbedRulesTests
{
    private const string Expected = "https://www.aparat.com/video/video/embed/videohash/AbC12/vt/frame";

    [Theory]
    [InlineData("https://www.aparat.com/v/AbC12")]
    [InlineData("https://aparat.com/v/AbC12")]
    [InlineData("http://www.aparat.com/v/AbC12/")]
    [InlineData("https://www.aparat.com/v/AbC12?playlist=5")]
    [InlineData("https://www.aparat.com/video/video/embed/videohash/AbC12/vt/frame")]
    public void AparatVideoUrls_BecomeTheCanonicalEmbedUrl(string url)
    {
        Assert.True(AparatEmbedRules.TryBuildEmbedUrl(url, out var embed));
        Assert.Equal(Expected, embed);
    }

    [Theory]
    [InlineData("https://evil.example/v/AbC12")]
    [InlineData("https://www.aparat.com.evil.example/v/AbC12")]
    [InlineData("https://www.youtube.com/watch?v=abc")]
    [InlineData("https://www.aparat.com/")]
    [InlineData("https://www.aparat.com/v/")]
    [InlineData("https://www.aparat.com/v/ab\"onload=\"x")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    [InlineData(null)]
    public void OtherUrls_AreNotEmbedded(string? url)
    {
        Assert.False(AparatEmbedRules.TryBuildEmbedUrl(url, out var embed));
        Assert.Equal(string.Empty, embed);
    }
}
