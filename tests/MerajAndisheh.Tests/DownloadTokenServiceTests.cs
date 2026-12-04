using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Downloads;
using Microsoft.AspNetCore.DataProtection;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۴: توکن واقعی با Data Protection؛ همان مثال ۳.۶ با ساعت دست‌ساز.</summary>
public class DownloadTokenServiceTests
{
    private static (DownloadTokenService Service, FakeClock Clock, IDataProtectionProvider Provider) Create()
    {
        var provider = new EphemeralDataProtectionProvider();
        var clock = new FakeClock(new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc));
        return (new DownloadTokenService(provider, clock), clock, provider);
    }

    [Fact]
    public void Token_IsValidForTheSameUser_ThenExpiresAfterFiveMinutes()
    {
        var (service, clock, _) = Create();
        var token = service.Create(7, 42);

        clock.Advance(TimeSpan.FromMinutes(4));
        var early = service.Validate(token, 7);
        Assert.Equal(DownloadTokenStatus.Valid, early.Status);
        Assert.Equal(42, early.FileId);

        clock.Advance(TimeSpan.FromMinutes(2)); // ۶ دقیقه بعد از ساخت
        Assert.Equal(DownloadTokenStatus.Expired, service.Validate(token, 7).Status);
    }

    [Fact]
    public void Token_OfAnotherUser_IsRejected()
    {
        var (service, _, _) = Create();
        var token = service.Create(7, 42);

        Assert.Equal(DownloadTokenStatus.WrongUser, service.Validate(token, 8).Status);
        Assert.Equal(DownloadTokenStatus.WrongUser, service.Validate(token, null).Status);
    }

    [Fact]
    public void TamperedGarbageAndEmptyTokens_AreInvalid()
    {
        var (service, _, _) = Create();
        var token = service.Create(7, 42);
        var tampered = token[..^3] + (token.EndsWith("AAA") ? "BBB" : "AAA");

        Assert.Equal(DownloadTokenStatus.Invalid, service.Validate(tampered, 7).Status);
        Assert.Equal(DownloadTokenStatus.Invalid, service.Validate("not-a-token", 7).Status);
        Assert.Equal(DownloadTokenStatus.Invalid, service.Validate("", 7).Status);
        Assert.Equal(DownloadTokenStatus.Invalid, service.Validate(null, 7).Status);
    }

    [Fact]
    public void Token_FromAnotherKeyRing_IsInvalid()
    {
        var (service, _, _) = Create();
        var (other, _, _) = Create();

        Assert.Equal(DownloadTokenStatus.Invalid, other.Validate(service.Create(7, 42), 7).Status);
    }

    [Fact]
    public void EachCreatedToken_IsDifferent()
    {
        var (service, _, _) = Create();

        Assert.NotEqual(service.Create(7, 42), service.Create(7, 42));
    }
}
