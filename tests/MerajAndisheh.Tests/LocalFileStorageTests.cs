using System.Text;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>معیارهای مرحله‌ی ۷ برای لایه‌ی ذخیره‌سازی: کلید، نام GUID، حذف، و امنیت مسیر.</summary>
public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "meraj-storage-tests-" + Guid.NewGuid().ToString("N"));
    private readonly FakeClock _clock = new(new DateTime(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc));

    private LocalFileStorage CreateStorage()
        => new(Options.Create(new FileStorageOptions { RootPath = _root }), _clock);

    private static MemoryStream Content(string text = "hello") => new(Encoding.UTF8.GetBytes(text));

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task Save_ReturnsAValidPrivateKey_AndStoresTheContent()
    {
        var storage = CreateStorage();

        var key = await storage.SaveAsync(Content("pdf-bytes"), "report.pdf", "application/pdf");

        Assert.True(StorageKeyRules.IsValid(key));
        Assert.StartsWith("files/2026/11/", key);
        Assert.EndsWith(".pdf", key);

        await using var stream = await storage.OpenReadAsync(key);
        using var reader = new StreamReader(stream);
        Assert.Equal("pdf-bytes", await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task Save_PublicArea_UsesThePublicPrefix()
    {
        var storage = CreateStorage();

        var key = await storage.SaveAsync(Content(), "thumb.png", "image/png", StorageArea.Public);

        Assert.StartsWith("public/2026/11/", key);
    }

    [Fact]
    public async Task OnDisk_NameIsRandomGuid_AndOriginalNameNeverAppears()
    {
        var storage = CreateStorage();

        var key = await storage.SaveAsync(Content(), "گزارش محرمانه.pdf", "application/pdf");

        var files = Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).ToList();
        var onlyFile = Assert.Single(files);

        Assert.DoesNotContain("گزارش", onlyFile);
        Assert.Matches("^[0-9a-f]{32}$", Path.GetFileNameWithoutExtension(onlyFile));
        Assert.Equal(key.Replace('/', Path.DirectorySeparatorChar), Path.GetRelativePath(_root, onlyFile));
    }

    [Fact]
    public async Task TwoSavesOfTheSameFile_GetDifferentKeys()
    {
        var storage = CreateStorage();

        var first = await storage.SaveAsync(Content(), "a.pdf", "application/pdf");
        var second = await storage.SaveAsync(Content(), "a.pdf", "application/pdf");

        Assert.NotEqual(first, second);
    }

    [Fact]
    public async Task WeirdExtension_FallsBackToBin_AndNeverEscapesTheKeyShape()
    {
        var storage = CreateStorage();

        var key = await storage.SaveAsync(Content(), "evil.../..\\x", "application/octet-stream");

        Assert.True(StorageKeyRules.IsValid(key));
        Assert.EndsWith(".bin", key);
    }

    [Fact]
    public async Task Exists_AndDelete_Work_AndDeleteTwiceIsHarmless()
    {
        var storage = CreateStorage();
        var key = await storage.SaveAsync(Content(), "a.pdf", "application/pdf");

        Assert.True(await storage.ExistsAsync(key));

        await storage.DeleteAsync(key);
        Assert.False(await storage.ExistsAsync(key));

        await storage.DeleteAsync(key); // دوباره: بدون خطا
    }

    [Fact]
    public async Task Open_MissingFile_ThrowsFileNotFound()
    {
        var storage = CreateStorage();
        var missing = StorageKeyRules.Build(StorageArea.Private, _clock.UtcNow, Guid.NewGuid(), "pdf");

        await Assert.ThrowsAsync<FileNotFoundException>(() => storage.OpenReadAsync(missing));
    }

    [Theory]
    [InlineData("../secret.txt")]
    [InlineData("files/../../secret.pdf")]
    [InlineData("/etc/passwd")]
    [InlineData("")]
    [InlineData("files/2026/11/report.pdf")]
    public async Task SuspiciousKeys_AreRejected_ByEveryOperation(string key)
    {
        var storage = CreateStorage();

        await Assert.ThrowsAsync<ArgumentException>(() => storage.OpenReadAsync(key));
        await Assert.ThrowsAsync<ArgumentException>(() => storage.DeleteAsync(key));
        await Assert.ThrowsAsync<ArgumentException>(() => storage.ExistsAsync(key));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("relative/path")]
    public void RootPath_MustBeAbsolute(string rootPath)
    {
        var options = Options.Create(new FileStorageOptions { RootPath = rootPath });

        Assert.Throws<InvalidOperationException>(() => new LocalFileStorage(options, _clock));
    }
}
