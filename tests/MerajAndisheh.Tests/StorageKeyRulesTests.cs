using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>کلید ذخیره‌سازی سخت‌گیرانه است؛ هیچ مسیر مشکوکی به دیسک نمی‌رسد و فایل غیرتصویری عمومی نمی‌شود.</summary>
public class StorageKeyRulesTests
{
    private static readonly Guid Id = Guid.Parse("0123456789abcdef0123456789abcdef");
    private static readonly DateTime Now = new(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Build_PrivateKey_HasExpectedShape()
    {
        Assert.Equal("files/2026/11/0123456789abcdef0123456789abcdef.pdf",
            StorageKeyRules.Build(StorageArea.Private, Now, Id, "pdf"));
    }

    [Fact]
    public void Build_PublicKey_HasExpectedShape()
    {
        Assert.Equal("public/2026/11/0123456789abcdef0123456789abcdef.jpg",
            StorageKeyRules.Build(StorageArea.Public, Now, Id, "jpg"));
    }

    [Fact]
    public void BuiltKeys_AreAlwaysValid()
    {
        Assert.True(StorageKeyRules.IsValid(StorageKeyRules.Build(StorageArea.Private, Now, Guid.NewGuid(), "mp4")));
        Assert.True(StorageKeyRules.IsValid(StorageKeyRules.Build(StorageArea.Public, Now, Guid.NewGuid(), "webp")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("../secret.txt")]
    [InlineData("files/../../secret.pdf")]
    [InlineData("files/2026/11/../../../x.pdf")]
    [InlineData("/etc/passwd")]
    [InlineData(@"C:\Windows\win.ini")]
    [InlineData("files/2026/11/0123456789abcdef0123456789abcdef")]
    [InlineData("files/2026/11/report.pdf")]
    [InlineData("other/2026/11/0123456789abcdef0123456789abcdef.pdf")]
    [InlineData("files/2026/11/0123456789ABCDEF0123456789ABCDEF.pdf")]
    [InlineData("files/۲۰۲۶/11/0123456789abcdef0123456789abcdef.pdf")]
    [InlineData("files/2026/11/0123456789abcdef0123456789abcdef.pdf\\..\\x")]
    [InlineData("files/2026/11/0123456789abcdef0123456789abcdef.pdf\n")]
    public void SuspiciousKeys_AreInvalid(string? key)
    {
        Assert.False(StorageKeyRules.IsValid(key));
    }

    [Fact]
    public void PublicMediaPath_ForAPublicImage_ResolvesToItsKey()
    {
        Assert.True(StorageKeyRules.TryGetPublicImageKey("2026/11/0123456789abcdef0123456789abcdef.jpg", out var key));
        Assert.Equal("public/2026/11/0123456789abcdef0123456789abcdef.jpg", key);
    }

    [Theory]
    [InlineData("2026/11/0123456789abcdef0123456789abcdef.pdf")]   // غیرتصویری
    [InlineData("2026/11/0123456789abcdef0123456789abcdef.mp4")]
    [InlineData("2026/11/0123456789abcdef0123456789abcdef.svg")]
    [InlineData("../files/2026/11/0123456789abcdef0123456789abcdef.png")]
    [InlineData("../../etc/passwd")]
    [InlineData("")]
    [InlineData(null)]
    public void PublicMediaPath_ForAnythingElse_IsRefused(string? path)
    {
        Assert.False(StorageKeyRules.TryGetPublicImageKey(path, out _));
    }

    [Fact]
    public void PrivateKey_CanNeverBeReachedThroughThePublicPath()
    {
        // حتی اگر کسی «files/...» را زیر /media بخواهد، پیشوند عمومی جلوی آن اضافه می‌شود و کلید معتبر نمی‌شود
        Assert.False(StorageKeyRules.TryGetPublicImageKey("files/2026/11/0123456789abcdef0123456789abcdef.png", out _));
    }

    [Fact]
    public void PublicUrlFor_OnlyExistsForPublicKeys()
    {
        Assert.Equal("/media/2026/11/0123456789abcdef0123456789abcdef.png",
            StorageKeyRules.PublicUrlFor("public/2026/11/0123456789abcdef0123456789abcdef.png"));
        Assert.Null(StorageKeyRules.PublicUrlFor("files/2026/11/0123456789abcdef0123456789abcdef.png"));
        Assert.Null(StorageKeyRules.PublicUrlFor(null));
    }

    [Fact]
    public void ExtensionOf_ReadsTheKeyExtension()
    {
        Assert.Equal("pdf", StorageKeyRules.ExtensionOf("files/2026/11/0123456789abcdef0123456789abcdef.pdf"));
        Assert.Null(StorageKeyRules.ExtensionOf("not-a-key"));
    }
}
