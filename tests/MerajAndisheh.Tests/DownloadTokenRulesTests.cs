using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۴: قواعد خالص توکن دانلود (بخش ۳.۶، مثال ۱۰:۰۰ / ۱۰:۰۴ / ۱۰:۰۶).</summary>
public class DownloadTokenRulesTests
{
    private static readonly DateTime T0 = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Lifetime_IsFiveMinutes() => Assert.Equal(TimeSpan.FromMinutes(5), DownloadTokenRules.Lifetime);

    [Fact]
    public void SpecExample_OpenedAfterFourMinutes_Succeeds()
    {
        var payload = DownloadTokenRules.Create(7, 42, T0);
        var check = DownloadTokenRules.Evaluate(payload, 7, T0.AddMinutes(4));

        Assert.Equal(DownloadTokenStatus.Valid, check.Status);
        Assert.Equal(42, check.FileId);
    }

    [Fact]
    public void SpecExample_OpenedAfterSixMinutes_IsExpired()
        => Assert.Equal(DownloadTokenStatus.Expired, DownloadTokenRules.Evaluate(DownloadTokenRules.Create(7, 42, T0), 7, T0.AddMinutes(6)).Status);

    [Fact]
    public void ExactlyAtExpiry_IsStillValid_AndOneSecondLaterIsExpired()
    {
        var payload = DownloadTokenRules.Create(7, 42, T0);

        Assert.Equal(DownloadTokenStatus.Valid, DownloadTokenRules.Evaluate(payload, 7, T0.AddMinutes(5)).Status);
        Assert.Equal(DownloadTokenStatus.Expired, DownloadTokenRules.Evaluate(payload, 7, T0.AddMinutes(5).AddSeconds(1)).Status);
    }

    [Fact]
    public void AnotherUser_IsRejected_EvenWhenExpired()
    {
        var payload = DownloadTokenRules.Create(7, 42, T0);

        Assert.Equal(DownloadTokenStatus.WrongUser, DownloadTokenRules.Evaluate(payload, 8, T0.AddMinutes(1)).Status);
        Assert.Equal(DownloadTokenStatus.WrongUser, DownloadTokenRules.Evaluate(payload, 8, T0.AddHours(1)).Status);
        Assert.Equal(DownloadTokenStatus.WrongUser, DownloadTokenRules.Evaluate(payload, null, T0.AddMinutes(1)).Status);
    }

    [Fact]
    public void SerializeAndParse_RoundTrip()
    {
        var payload = DownloadTokenRules.Create(7, 42, T0);

        Assert.True(DownloadTokenRules.TryParse(DownloadTokenRules.Serialize(payload), out var parsed));
        Assert.Equal(7, parsed.UserId);
        Assert.Equal(42, parsed.FileId);
        Assert.Equal(payload.ExpiresAtUtc, parsed.ExpiresAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("garbage")]
    [InlineData("v2|1|2|1000")]
    [InlineData("v1|1|2")]
    [InlineData("v1|1|2|1000|extra")]
    [InlineData("v1|x|2|1000")]
    [InlineData("v1|0|2|1000")]
    [InlineData("v1|1|-2|1000")]
    [InlineData("v1|1|2|abc")]
    [InlineData("v1|1|2|99999999999999999999")]
    public void MalformedPayloads_AreRejected(string? text) => Assert.False(DownloadTokenRules.TryParse(text, out _));
}
