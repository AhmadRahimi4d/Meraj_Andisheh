using System.Text;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>
/// معیارهای تکمیل مرحله‌ی ۷ (آپلود کامل: اعتبارسنجی + ذخیره روی دیسک واقعی موقت).
/// </summary>
public sealed class FileUploadServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "meraj-upload-tests-" + Guid.NewGuid().ToString("N"));
    private readonly FakeClock _clock = new(new DateTime(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc));
    private const long Mb = 1024L * 1024L;

    private FileUploadService CreateService(UploadLimits? limits = null)
    {
        var storage = new LocalFileStorage(Options.Create(new FileStorageOptions { RootPath = _root }), _clock);
        return new FileUploadService(storage, new FakeUploadLimitsProvider(limits ?? UploadLimits.Default));
    }

    private static byte[] PdfBytes(int totalLength = 64)
    {
        var bytes = new byte[totalLength];
        Encoding.ASCII.GetBytes("%PDF-1.7\n").CopyTo(bytes, 0);
        return bytes;
    }

    private static byte[] PngBytes() => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];

    private int FilesOnDisk()
        => Directory.Exists(_root) ? Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Count() : 0;

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task ValidPdf_IsUploaded_AndTheKeyIsReturned()
    {
        var service = CreateService();
        var bytes = PdfBytes(200);

        var result = await service.UploadAsync(new MemoryStream(bytes), "گزارش.pdf");

        Assert.True(result.Succeeded);
        Assert.NotNull(result.File);
        Assert.True(StorageKeyRules.IsValid(result.File!.Key));
        Assert.Equal("گزارش.pdf", result.File.OriginalFileName);   // نام اصلی فقط در نتیجه می‌ماند
        Assert.Equal("application/pdf", result.File.MimeType);
        Assert.Equal(200, result.File.SizeBytes);
        Assert.Equal(UploadCategory.Document, result.File.Category);
        Assert.Equal(1, FilesOnDisk());
    }

    [Fact]
    public async Task ExeRenamedToPdf_IsRejected_AndNothingTouchesTheDisk()
    {
        var service = CreateService();
        byte[] exe = [0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0, 0xFF, 0xFF, 0, 0, 0xB8];

        var result = await service.UploadAsync(new MemoryStream(exe), "setup.pdf");

        Assert.False(result.Succeeded);
        Assert.Equal(UploadError.SignatureMismatch, result.Error);
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task FileBiggerThanTheLimit_IsRejected_AndNothingTouchesTheDisk()
    {
        var service = CreateService(new UploadLimits(MaxVideoMb: 500, MaxOtherMb: 1));
        var bytes = PdfBytes((int)(2 * Mb));

        var result = await service.UploadAsync(new MemoryStream(bytes), "big.pdf");

        Assert.Equal(UploadError.TooLarge, result.Error);
        Assert.Equal(1, result.LimitMb);
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task ForbiddenExtension_IsRejected()
    {
        var service = CreateService();

        var result = await service.UploadAsync(new MemoryStream(PdfBytes()), "run.exe");

        Assert.Equal(UploadError.ExtensionForbidden, result.Error);
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task PublicImage_IsStoredUnderThePublicPrefix_WithAPublicUrl()
    {
        var service = CreateService();

        var result = await service.UploadAsync(new MemoryStream(PngBytes()), "thumb.png", StorageArea.Public);

        Assert.True(result.Succeeded);
        Assert.StartsWith("public/", result.File!.Key);
        Assert.NotNull(StorageKeyRules.PublicUrlFor(result.File.Key));
    }

    [Fact]
    public async Task PublicArea_RejectsNonImages()
    {
        var service = CreateService();

        var result = await service.UploadAsync(new MemoryStream(PdfBytes()), "doc.pdf", StorageArea.Public);

        Assert.Equal(UploadError.PublicRequiresImage, result.Error);
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task PrivatePdf_HasNoPublicUrl_AndCannotBeServedThroughThePublicPath()
    {
        var service = CreateService();

        var result = await service.UploadAsync(new MemoryStream(PdfBytes()), "doc.pdf");

        var key = result.File!.Key;
        Assert.Null(StorageKeyRules.PublicUrlFor(key));
        Assert.False(StorageKeyRules.TryGetPublicImageKey(key["files/".Length..], out _));
    }

    [Fact]
    public async Task SavedFileContent_IsExactlyWhatWasUploaded_EvenAfterTheHeaderPeek()
    {
        var storage = new LocalFileStorage(Options.Create(new FileStorageOptions { RootPath = _root }), _clock);
        var service = new FileUploadService(storage, new FakeUploadLimitsProvider(UploadLimits.Default));
        var bytes = PdfBytes(500);
        for (var i = 9; i < bytes.Length; i++) bytes[i] = (byte)(i % 251);

        var result = await service.UploadAsync(new MemoryStream(bytes), "a.pdf");

        await using var stored = await storage.OpenReadAsync(result.File!.Key);
        using var copy = new MemoryStream();
        await stored.CopyToAsync(copy);
        Assert.Equal(bytes, copy.ToArray());
    }

    [Fact]
    public async Task PathInUploadedName_IsStripped()
    {
        var service = CreateService();

        var result = await service.UploadAsync(new MemoryStream(PdfBytes()), @"C:\Users\x\Desktop\report.pdf");

        Assert.Equal("report.pdf", result.File!.OriginalFileName);
    }

    [Fact]
    public async Task NonSeekableStream_IsRefusedWithAClearError()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(() => service.UploadAsync(new NonSeekableStream(PdfBytes()), "a.pdf"));
    }

    private sealed class NonSeekableStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override bool CanSeek => false;
    }
}
