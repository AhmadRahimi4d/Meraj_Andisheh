using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>لینک خارجی (آپارات و مانند آن) باید نشانی مطلق و امن http یا https باشد (بخش ۳.۴).</summary>
public class ExternalLinkRulesTests
{
    [Theory]
    [InlineData("https://www.aparat.com/v/abc123")]
    [InlineData("http://example.org/a?b=c")]
    [InlineData("  https://www.aparat.com/v/abc123  ")]
    public void ValidLinks_AreAccepted(string input)
    {
        Assert.True(ExternalLinkRules.TryNormalize(input, out var normalized));
        Assert.StartsWith("http", normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("aparat.com/v/abc")]
    [InlineData("/relative/path")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.org/file")]
    [InlineData("file:///C:/secret.txt")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("https://user:pass@example.org/")]
    public void UnsafeOrInvalidLinks_AreRejected(string? input)
    {
        Assert.False(ExternalLinkRules.TryNormalize(input, out var normalized));
        Assert.Equal(string.Empty, normalized);
    }

    [Fact]
    public void TooLongLink_IsRejected()
    {
        var url = "https://example.org/" + new string('a', 1000);

        Assert.False(ExternalLinkRules.TryNormalize(url, out _));
    }

    [Fact]
    public void HostOf_ReturnsTheHost()
    {
        Assert.Equal("www.aparat.com", ExternalLinkRules.HostOf("https://www.aparat.com/v/abc"));
        Assert.Null(ExternalLinkRules.HostOf("not a url"));
        Assert.Null(ExternalLinkRules.HostOf(null));
    }
}
