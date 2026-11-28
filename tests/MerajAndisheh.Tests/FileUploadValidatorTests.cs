using System.Text;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>معیارهای مرحله‌ی ۷: پذیرش فایل معتبر، رد exe تغییرنام‌داده، رد فایل بزرگ‌تر از سقف.</summary>
public class FileUploadValidatorTests
{
    private static readonly UploadLimits Limits = new(MaxVideoMb: 500, MaxOtherMb: 100);
    private static readonly byte[] PdfHeader = Encoding.ASCII.GetBytes("%PDF-1.7\n.......");
    private static readonly byte[] PngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 0, 0, 0, 0];
    private static readonly byte[] Mp4Header = Encoding.ASCII.GetBytes("....ftypisom....");
    private static readonly byte[] ExeHeader = [0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0, 0xFF, 0xFF, 0, 0];

    private const long Mb = 1024L * 1024L;

    [Fact]
    public void ValidPdf_IsAccepted()
    {
        var result = FileUploadValidator.Validate("report.pdf", 5 * Mb, PdfHeader, Limits, StorageArea.Private);

        Assert.True(result.IsValid);
        Assert.Equal("pdf", result.Extension);
        Assert.Equal(UploadCategory.Document, result.Category);
        Assert.Equal("application/pdf", result.MimeType);
    }

    [Fact]
    public void ExeRenamedToPdf_IsRejected_BecauseSignatureDoesNotMatch()
    {
        var result = FileUploadValidator.Validate("setup.pdf", 1 * Mb, ExeHeader, Limits, StorageArea.Private);

        Assert.False(result.IsValid);
        Assert.Equal(UploadError.SignatureMismatch, result.Error);
    }

    [Theory]
    [InlineData("setup.exe")]
    [InlineData("run.bat")]
    [InlineData("x.ps1")]
    [InlineData("page.html")]
    [InlineData("logo.svg")]
    [InlineData("lib.dll")]
    public void ForbiddenExtensions_AreRejectedWithTheForbiddenError(string name)
    {
        var result = FileUploadValidator.Validate(name, 1 * Mb, ExeHeader, Limits, StorageArea.Private);

        Assert.Equal(UploadError.ExtensionForbidden, result.Error);
    }

    [Theory]
    [InlineData("data.csv")]
    [InlineData("noextension")]
    [InlineData("notes.txt")]
    public void UnknownOrMissingExtension_IsNotAllowed(string name)
    {
        var result = FileUploadValidator.Validate(name, 1 * Mb, PdfHeader, Limits, StorageArea.Private);

        Assert.Equal(UploadError.ExtensionNotAllowed, result.Error);
    }

    [Fact]
    public void FileBiggerThanOtherLimit_IsRejected_AndReportsTheLimit()
    {
        var result = FileUploadValidator.Validate("big.pdf", 100 * Mb + 1, PdfHeader, Limits, StorageArea.Private);

        Assert.Equal(UploadError.TooLarge, result.Error);
        Assert.Equal(100, result.LimitMb);
    }

    [Fact]
    public void FileExactlyAtTheLimit_IsAccepted()
    {
        var result = FileUploadValidator.Validate("edge.pdf", 100 * Mb, PdfHeader, Limits, StorageArea.Private);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Video_UsesTheVideoLimit_NotTheOtherLimit()
    {
        var allowed = FileUploadValidator.Validate("clip.mp4", 400 * Mb, Mp4Header, Limits, StorageArea.Private);
        var tooBig = FileUploadValidator.Validate("clip.mp4", 500 * Mb + 1, Mp4Header, Limits, StorageArea.Private);

        Assert.True(allowed.IsValid);
        Assert.Equal(UploadError.TooLarge, tooBig.Error);
        Assert.Equal(500, tooBig.LimitMb);
    }

    [Fact]
    public void ChangedLimit_IsAppliedImmediately()
    {
        var strict = new UploadLimits(MaxVideoMb: 500, MaxOtherMb: 1);

        var result = FileUploadValidator.Validate("small.pdf", 2 * Mb, PdfHeader, strict, StorageArea.Private);

        Assert.Equal(UploadError.TooLarge, result.Error);
        Assert.Equal(1, result.LimitMb);
    }

    [Fact]
    public void EmptyFile_IsRejected()
    {
        var result = FileUploadValidator.Validate("empty.pdf", 0, ReadOnlySpan<byte>.Empty, Limits, StorageArea.Private);

        Assert.Equal(UploadError.EmptyFile, result.Error);
    }

    [Fact]
    public void ExtensionCheck_IsCaseInsensitive()
    {
        var result = FileUploadValidator.Validate("REPORT.PDF", 1 * Mb, PdfHeader, Limits, StorageArea.Private);

        Assert.True(result.IsValid);
        Assert.Equal("pdf", result.Extension);
    }

    [Fact]
    public void DoubleExtension_UsesTheLastOne()
    {
        // «a.exe.pdf» با امضای pdf واقعی همان pdf است؛ با امضای exe رد می‌شود
        Assert.True(FileUploadValidator.Validate("a.exe.pdf", 1 * Mb, PdfHeader, Limits, StorageArea.Private).IsValid);
        Assert.Equal(UploadError.SignatureMismatch,
            FileUploadValidator.Validate("a.exe.pdf", 1 * Mb, ExeHeader, Limits, StorageArea.Private).Error);
    }

    [Fact]
    public void PublicArea_AcceptsImages_AndRejectsEverythingElse()
    {
        var png = FileUploadValidator.Validate("thumb.png", 1 * Mb, PngHeader, Limits, StorageArea.Public);
        var pdf = FileUploadValidator.Validate("doc.pdf", 1 * Mb, PdfHeader, Limits, StorageArea.Public);
        var video = FileUploadValidator.Validate("clip.mp4", 1 * Mb, Mp4Header, Limits, StorageArea.Public);

        Assert.True(png.IsValid);
        Assert.Equal(UploadError.PublicRequiresImage, pdf.Error);
        Assert.Equal(UploadError.PublicRequiresImage, video.Error);
    }

    [Fact]
    public void PngSignature_UnderJpgName_IsRejected()
    {
        var result = FileUploadValidator.Validate("photo.jpg", 1 * Mb, PngHeader, Limits, StorageArea.Private);

        Assert.Equal(UploadError.SignatureMismatch, result.Error);
    }

    [Fact]
    public void MissingName_IsInvalidName()
    {
        var result = FileUploadValidator.Validate(null, 1 * Mb, PdfHeader, Limits, StorageArea.Private);

        Assert.Equal(UploadError.InvalidName, result.Error);
    }
}
