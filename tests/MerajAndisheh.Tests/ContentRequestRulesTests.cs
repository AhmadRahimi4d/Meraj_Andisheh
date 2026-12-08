using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۷: قواعد خالص درخواست محتوا (بخش ۳.۱۳).</summary>
public class ContentRequestRulesTests
{
    [Fact]
    public void Limits_MatchTheSpec()
    {
        Assert.Equal(150, ContentRequestRules.TitleMaxLength);
        Assert.Equal(2000, ContentRequestRules.DescriptionMaxLength);
        Assert.Equal(3, ContentRequestRules.MaxOpenPerUser);
    }

    [Fact]
    public void Validate_AcceptsACompleteRequest_WithOrWithoutLink()
    {
        Assert.Equal(ContentRequestValidation.Ok, ContentRequestRules.Validate("عنوان", "توضیح", null));
        Assert.Equal(ContentRequestValidation.Ok, ContentRequestRules.Validate("عنوان", "توضیح", "   "));
        Assert.Equal(ContentRequestValidation.Ok, ContentRequestRules.Validate("عنوان", "توضیح", "https://example.com/a"));
        Assert.Equal(ContentRequestValidation.Ok, ContentRequestRules.Validate("عنوان", "توضیح", "http://example.com"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n  ")]
    public void Validate_RejectsAnEmptyTitle(string? title)
        => Assert.Equal(ContentRequestValidation.TitleEmpty, ContentRequestRules.Validate(title, "توضیح", null));

    [Fact]
    public void Validate_TitleLimitIs150_AfterCleaning()
    {
        Assert.Equal(ContentRequestValidation.Ok, ContentRequestRules.Validate(new string('ا', 150), "توضیح", null));
        Assert.Equal(ContentRequestValidation.TitleTooLong, ContentRequestRules.Validate(new string('ا', 151), "توضیح", null));

        // فاصله‌های اضافی پیش از شمارش تمیز می‌شوند
        Assert.Equal(ContentRequestValidation.Ok, ContentRequestRules.Validate("  " + new string('ا', 150) + "  ", "توضیح", null));
    }

    [Fact]
    public void Validate_DescriptionIsRequired_AndLimitIs2000()
    {
        Assert.Equal(ContentRequestValidation.DescriptionEmpty, ContentRequestRules.Validate("عنوان", null, null));
        Assert.Equal(ContentRequestValidation.DescriptionEmpty, ContentRequestRules.Validate("عنوان", "   ", null));
        Assert.Equal(ContentRequestValidation.Ok, ContentRequestRules.Validate("عنوان", new string('ب', 2000), null));
        Assert.Equal(ContentRequestValidation.DescriptionTooLong, ContentRequestRules.Validate("عنوان", new string('ب', 2001), null));
    }

    [Theory]
    [InlineData("ftp://example.com/file")]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html;base64,AAAA")]
    [InlineData("example.com")]
    [InlineData("just some text")]
    [InlineData("//example.com")]
    public void Validate_RejectsLinksThatAreNotHttpOrHttps(string link)
        => Assert.Equal(ContentRequestValidation.LinkInvalid, ContentRequestRules.Validate("عنوان", "توضیح", link));

    [Fact]
    public void NormalizeLink_ReturnsTheCleanAbsoluteUri_OrNullWhenEmpty()
    {
        Assert.Equal("https://example.com/", ContentRequestRules.NormalizeLink("  HTTPS://example.com  ", out var valid));
        Assert.True(valid);

        Assert.Null(ContentRequestRules.NormalizeLink("   ", out var emptyValid));
        Assert.True(emptyValid);

        Assert.Null(ContentRequestRules.NormalizeLink("nonsense", out var badValid));
        Assert.False(badValid);
    }

    [Fact]
    public void CleanTitle_CollapsesWhitespaceAndNewlines()
    {
        Assert.Equal("سلام دنیا", ContentRequestRules.CleanTitle("  سلام \n   دنیا  "));
        Assert.Null(ContentRequestRules.CleanTitle("  \t "));
    }

    [Fact]
    public void CleanDescription_KeepsInnerNewlines_ButTrimsTheEdges()
    {
        Assert.Equal("خط اول\nخط دوم", ContentRequestRules.CleanDescription("  خط اول\nخط دوم \n"));
        Assert.Null(ContentRequestRules.CleanDescription(" \n "));
    }

    [Fact]
    public void OpenMeansSubmittedOrInProgress_Only()
    {
        Assert.True(ContentRequestRules.IsOpen(ContentRequestStatus.Submitted));
        Assert.True(ContentRequestRules.IsOpen(ContentRequestStatus.InProgress));
        Assert.False(ContentRequestRules.IsOpen(ContentRequestStatus.Done));
        Assert.False(ContentRequestRules.IsOpen(ContentRequestStatus.Rejected));
    }

    [Fact]
    public void LinkingContent_IsOnlyAllowedForDoneRequests()
    {
        Assert.True(ContentRequestRules.CanLinkContent(ContentRequestStatus.Done));
        Assert.False(ContentRequestRules.CanLinkContent(ContentRequestStatus.Submitted));
        Assert.False(ContentRequestRules.CanLinkContent(ContentRequestStatus.InProgress));
        Assert.False(ContentRequestRules.CanLinkContent(ContentRequestStatus.Rejected));
    }

    [Fact]
    public void StatusKeys_RoundTrip_AndUnknownKeysAreRejected()
    {
        foreach (var status in Enum.GetValues<ContentRequestStatus>())
        {
            Assert.True(ContentRequestRules.TryParseStatus(ContentRequestRules.StatusKey(status), out var parsed));
            Assert.Equal(status, parsed);
        }

        Assert.True(ContentRequestRules.TryParseStatus("INPROGRESS", out var upper));
        Assert.Equal(ContentRequestStatus.InProgress, upper);

        Assert.False(ContentRequestRules.TryParseStatus("all", out _));
        Assert.False(ContentRequestRules.TryParseStatus("", out _));
        Assert.False(ContentRequestRules.TryParseStatus(null, out _));
    }

    [Fact]
    public void AdminNote_LimitIs1000_AndEmptyMeansNoNote()
    {
        Assert.False(ContentRequestRules.IsNoteTooLong(null));
        Assert.False(ContentRequestRules.IsNoteTooLong(new string('ن', 1000)));
        Assert.True(ContentRequestRules.IsNoteTooLong(new string('ن', 1001)));

        Assert.Null(ContentRequestRules.CleanNote("   "));
        Assert.Equal("متن", ContentRequestRules.CleanNote("  متن "));
    }
}
