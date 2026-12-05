using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۶: قواعد خالص نظرات (بخش ۳.۱۲).</summary>
public class CommentRulesTests
{
    [Fact]
    public void ValidComment_IsOk() => Assert.Equal(CommentValidation.Ok, CommentRules.Validate("  نظر خوبی بود، ممنون. ", 1000));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n ")]
    public void EmptyComment_IsRejected(string? body) => Assert.Equal(CommentValidation.Empty, CommentRules.Validate(body, 1000));

    [Fact]
    public void MaxLength_IsInclusive_AndMeasuredAfterTrimming()
    {
        Assert.Equal(CommentValidation.Ok, CommentRules.Validate(new string('م', 1000), 1000));
        Assert.Equal(CommentValidation.Ok, CommentRules.Validate("  " + new string('م', 1000) + "  ", 1000));
        Assert.Equal(CommentValidation.TooLong, CommentRules.Validate(new string('م', 1001), 1000));
        Assert.Equal(CommentValidation.TooLong, CommentRules.Validate(new string('م', 51), 50));
    }

    [Theory]
    [InlineData("ببینید http://example.org/x")]
    [InlineData("https://example.org")]
    [InlineData("HTTPS://EXAMPLE.ORG")]
    [InlineData("ftp://files.example")]
    [InlineData("www.example")]
    [InlineData("سایت example.com را ببینید")]
    [InlineData("برو به site.ir")]
    [InlineData("http ://x")]
    public void Links_AreRejected(string body) => Assert.Equal(CommentValidation.HasLink, CommentRules.Validate(body, 1000));

    [Theory]
    [InlineData("عدد ۳.۵ را دیدم")]
    [InlineData("سلام. خوب بود.")]
    [InlineData("نسخه 2.0 عالی است")]
    [InlineData("به نظرم کتاب.خوبی بود")]
    public void OrdinaryTextWithDots_IsNotALink(string body) => Assert.Equal(CommentValidation.Ok, CommentRules.Validate(body, 1000));

    [Theory]
    [InlineData(true, false, CommentStatus.Pending)]   // کودک
    [InlineData(false, true, CommentStatus.Pending)]   // کلمه‌ی ممنوع، حتی از بزرگسال
    [InlineData(true, true, CommentStatus.Pending)]
    [InlineData(false, false, CommentStatus.Published)] // بزرگسال، فوری
    public void InitialStatus_FollowsTheSpec(bool isChild, bool blocked, CommentStatus expected)
        => Assert.Equal(expected, CommentRules.InitialStatus(isChild, blocked));

    [Fact]
    public void ChildIsDeterminedByTheAgeGroupKey()
    {
        Assert.True(CommentRules.IsChild("child"));
        Assert.False(CommentRules.IsChild("teen"));
        Assert.False(CommentRules.IsChild("adult"));
        Assert.False(CommentRules.IsChild(null));
    }

    [Fact]
    public void BlockedWords_AreMatchedAfterPersianNormalization()
    {
        var words = new[] { CommentRules.NormalizeBlockedWord("كلمه‌ی بد")! };

        Assert.True(CommentRules.ContainsBlockedWord("این یک کلمه ی بد است", words)); // ک عربی و نیم‌فاصله
        Assert.True(CommentRules.ContainsBlockedWord("این یک کلمه‌ی بد است", words));
        Assert.False(CommentRules.ContainsBlockedWord("این یک کلمه‌ی خوب است", words));
        Assert.False(CommentRules.ContainsBlockedWord("", words));
        Assert.False(CommentRules.ContainsBlockedWord("متن", []));
    }

    [Fact]
    public void BlockedWord_IsNormalizedAndBounded()
    {
        Assert.Equal(CommentRules.NormalizeBlockedWord("کتاب"), CommentRules.NormalizeBlockedWord("  كتاب "));
        Assert.Null(CommentRules.NormalizeBlockedWord("   "));
        Assert.Null(CommentRules.NormalizeBlockedWord(null));
        Assert.Null(CommentRules.NormalizeBlockedWord(new string('ب', 101)));
        Assert.NotNull(CommentRules.NormalizeBlockedWord(new string('ب', 100)));
    }

    [Fact]
    public void ReportReason_IsOptionalAndLimitedTo300()
    {
        Assert.Equal(string.Empty, CommentRules.CleanReportReason(null));
        Assert.Equal(string.Empty, CommentRules.CleanReportReason("   "));
        Assert.Equal("توهین", CommentRules.CleanReportReason(" توهین "));
        Assert.NotNull(CommentRules.CleanReportReason(new string('م', 300)));
        Assert.Null(CommentRules.CleanReportReason(new string('م', 301)));
    }

    [Fact]
    public void Limits_MatchTheSpec()
    {
        Assert.Equal(1000, CommentRules.DefaultMaxLength);
        Assert.Equal(5, CommentRules.MaxPerHour);
    }
}
