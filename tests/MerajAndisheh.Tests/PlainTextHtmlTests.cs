using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>تبدیل متن ساده‌ی خروجی هوش مصنوعی به HTML ساده‌ی مقاله (مرحله‌ی ۱۰).</summary>
public class PlainTextHtmlTests
{
    [Fact]
    public void Paragraphs_AreSeparatedByBlankLines_AndLinesInsideAreJoined()
    {
        var html = PlainTextHtml.ToHtml("اولین پاراگراف\nادامه‌ی همان\n\nدومین پاراگراف");

        Assert.Equal("<p>اولین پاراگراف ادامه‌ی همان</p><p>دومین پاراگراف</p>", html);
    }

    [Theory]
    [InlineData("# تیتر", "<h2>تیتر</h2>")]
    [InlineData("## تیتر", "<h2>تیتر</h2>")]
    [InlineData("### تیتر", "<h3>تیتر</h3>")]
    [InlineData("#### تیتر", "<h4>تیتر</h4>")]
    public void Headings_StartFromH2(string input, string expected)
    {
        Assert.Equal(expected, PlainTextHtml.ToHtml(input));
    }

    [Fact]
    public void BulletAndNumberedLists_BecomeLists()
    {
        Assert.Equal("<ul><li>یک</li><li>دو</li></ul>", PlainTextHtml.ToHtml("- یک\n- دو"));
        Assert.Equal("<ul><li>یک</li><li>دو</li></ul>", PlainTextHtml.ToHtml("* یک\n• دو"));
        Assert.Equal("<ol><li>یک</li><li>دو</li></ol>", PlainTextHtml.ToHtml("1. یک\n2) دو"));
    }

    [Fact]
    public void ListFollowedByParagraph_ClosesTheList()
    {
        Assert.Equal("<ul><li>یک</li></ul><p>متن بعدی</p>", PlainTextHtml.ToHtml("- یک\n\nمتن بعدی"));
    }

    [Fact]
    public void Quote_BecomesBlockquote()
    {
        Assert.Equal("<blockquote>سخن بزرگان</blockquote>", PlainTextHtml.ToHtml("> سخن بزرگان"));
    }

    [Fact]
    public void BoldItalicAndLinks_AreConverted()
    {
        var html = PlainTextHtml.ToHtml("این **مهم** و *کج* است و [لینک](https://example.org/a)");

        Assert.Equal("<p>این <strong>مهم</strong> و <em>کج</em> است و <a href=\"https://example.org/a\">لینک</a></p>", html);
    }

    [Fact]
    public void UnsafeLinkSchemes_AreNotConverted()
    {
        var html = PlainTextHtml.ToHtml("[کلیک](javascript:alert(1))");

        Assert.DoesNotContain("<a", html);
        Assert.DoesNotContain("href", html);
    }

    [Fact]
    public void PlainText_IsHtmlEncoded()
    {
        var html = PlainTextHtml.ToHtml("a < b & c <script>alert(1)</script>");

        Assert.Equal("<p>a &lt; b &amp; c &lt;script&gt;alert(1)&lt;/script&gt;</p>", html);
    }

    [Fact]
    public void TextThatIsAlreadyHtml_IsKeptAsIs()
    {
        Assert.Equal("<p>سلام</p><h2>تیتر</h2>", PlainTextHtml.ToHtml("  <p>سلام</p><h2>تیتر</h2>  "));
        Assert.True(PlainTextHtml.LooksLikeHtml("<strong>x</strong>"));
        Assert.False(PlainTextHtml.LooksLikeHtml("a < b > c"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n  ")]
    public void Blank_GivesEmpty(string? input)
    {
        Assert.Equal(string.Empty, PlainTextHtml.ToHtml(input));
    }
}
