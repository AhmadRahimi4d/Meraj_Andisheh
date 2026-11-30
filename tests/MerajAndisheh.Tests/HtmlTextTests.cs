using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>تبدیل HTML پاک‌سازی‌شده به متن ساده برای SearchText.</summary>
public class HtmlTextTests
{
    [Fact]
    public void Tags_AreRemoved_AndWordsStaySeparate()
    {
        var text = HtmlText.ToPlainText("<p>سلام</p><p>دنیا</p>");

        Assert.Equal(new[] { "سلام", "دنیا" }, text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void ScriptAndStyleContent_IsDropped()
    {
        var text = HtmlText.ToPlainText("<p>متن</p><script>alert('x')</script><style>p{color:red}</style>");

        Assert.DoesNotContain("alert", text);
        Assert.DoesNotContain("color", text);
        Assert.Contains("متن", text);
    }

    [Fact]
    public void HtmlEntities_AreDecoded()
    {
        Assert.Equal("a & b", HtmlText.ToPlainText("a &amp; b").Trim());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_GivesEmpty(string? html)
    {
        Assert.Equal(string.Empty, HtmlText.ToPlainText(html));
    }
}
