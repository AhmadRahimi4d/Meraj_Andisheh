using MerajAndisheh.Infrastructure.Content;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>معیار مرحله‌ی ۹: متن مقاله‌ی دارای تگ script پس از پاک‌سازی بی‌خطر است (HtmlSanitizer).</summary>
public class GanssContentHtmlSanitizerTests
{
    private readonly GanssContentHtmlSanitizer _sanitizer = new();

    [Fact]
    public void ScriptTag_IsRemoved_WithItsContent()
    {
        var clean = _sanitizer.Sanitize("<p>سلام</p><script>alert('x')</script>");

        Assert.DoesNotContain("<script", clean);
        Assert.DoesNotContain("alert", clean);
        Assert.Contains("سلام", clean);
    }

    [Fact]
    public void EventHandlerAttributes_AreRemoved()
    {
        var clean = _sanitizer.Sanitize("<p onclick=\"steal()\" onmouseover=\"x()\">متن</p>");

        Assert.DoesNotContain("onclick", clean);
        Assert.DoesNotContain("onmouseover", clean);
        Assert.Contains("متن", clean);
    }

    [Fact]
    public void JavascriptLinks_AreNeutralized()
    {
        var clean = _sanitizer.Sanitize("<a href=\"javascript:alert(1)\">لینک</a>");

        Assert.DoesNotContain("javascript:", clean);
    }

    [Fact]
    public void DangerousTags_AreRemoved()
    {
        var clean = _sanitizer.Sanitize("<iframe src=\"https://evil.example\"></iframe><img src=x onerror=alert(1)><form action=\"/x\"><input></form><p>ok</p>");

        Assert.DoesNotContain("<iframe", clean);
        Assert.DoesNotContain("<img", clean);
        Assert.DoesNotContain("<form", clean);
        Assert.DoesNotContain("onerror", clean);
        Assert.Contains("ok", clean);
    }

    [Fact]
    public void SimpleFormatting_IsKept()
    {
        var clean = _sanitizer.Sanitize("<h2>عنوان</h2><p><strong>پررنگ</strong> و <em>کج</em></p><ul><li>یک</li></ul><blockquote>نقل</blockquote><a href=\"https://example.org/\">لینک</a>");

        Assert.Contains("<h2>", clean);
        Assert.Contains("<strong>", clean);
        Assert.Contains("<em>", clean);
        Assert.Contains("<ul>", clean);
        Assert.Contains("<li>", clean);
        Assert.Contains("<blockquote>", clean);
        Assert.Contains("href=\"https://example.org/\"", clean);
    }

    [Fact]
    public void StyleAttribute_IsRemoved()
    {
        var clean = _sanitizer.Sanitize("<p style=\"position:fixed;top:0\">متن</p>");

        Assert.DoesNotContain("style", clean);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_GivesEmpty(string? html)
    {
        Assert.Equal(string.Empty, _sanitizer.Sanitize(html));
    }
}
