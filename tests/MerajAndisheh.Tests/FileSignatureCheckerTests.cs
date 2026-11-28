using System.Text;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>معیار مرحله‌ی ۷: امضای واقعی فایل (magic bytes) باید با پسوند بخواند.</summary>
public class FileSignatureCheckerTests
{
    private static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text);

    private static byte[] Header(params byte[] bytes)
    {
        var header = new byte[FileSignatureChecker.HeaderLength];
        Array.Copy(bytes, header, bytes.Length);
        return header;
    }

    [Theory]
    [InlineData("png")]
    [InlineData("jpg")]
    [InlineData("jpeg")]
    [InlineData("webp")]
    [InlineData("pdf")]
    [InlineData("mp4")]
    [InlineData("m4a")]
    [InlineData("webm")]
    [InlineData("mp3")]
    [InlineData("ogg")]
    [InlineData("zip")]
    [InlineData("docx")]
    [InlineData("xlsx")]
    [InlineData("pptx")]
    [InlineData("doc")]
    [InlineData("ppt")]
    public void ValidHeader_MatchesItsExtension(string extension)
    {
        Assert.True(FileSignatureChecker.Matches(extension, ValidHeaderFor(extension)));
    }

    [Theory]
    [InlineData("png")]
    [InlineData("jpg")]
    [InlineData("webp")]
    [InlineData("pdf")]
    [InlineData("mp4")]
    [InlineData("webm")]
    [InlineData("mp3")]
    [InlineData("ogg")]
    [InlineData("zip")]
    [InlineData("doc")]
    public void WindowsExecutable_IsNeverAcceptedAsAnythingElse(string extension)
    {
        // هر فایل اجرایی ویندوز با «MZ» شروع می‌شود
        var exe = Header(0x4D, 0x5A, 0x90, 0x00, 0x03);

        Assert.False(FileSignatureChecker.Matches(extension, exe));
    }

    [Fact]
    public void PdfHeader_IsNotAcceptedAsPng()
    {
        Assert.False(FileSignatureChecker.Matches("png", ValidHeaderFor("pdf")));
    }

    [Fact]
    public void UnknownExtension_NeverMatches()
    {
        Assert.False(FileSignatureChecker.Matches("exe", Header(0x4D, 0x5A)));
        Assert.False(FileSignatureChecker.Matches("", ValidHeaderFor("pdf")));
    }

    [Fact]
    public void TooShortHeader_DoesNotMatchAndDoesNotThrow()
    {
        Assert.False(FileSignatureChecker.Matches("png", new byte[] { 0x89, 0x50 }));
        Assert.False(FileSignatureChecker.Matches("mp4", Array.Empty<byte>()));
    }

    [Fact]
    public void RiffWithoutWebpMarker_IsNotWebp()
    {
        // فایل WAV هم با RIFF شروع می‌شود ولی webp نیست
        var wav = Ascii("RIFF....WAVE");

        Assert.False(FileSignatureChecker.Matches("webp", wav));
    }

    private static byte[] ValidHeaderFor(string extension) => extension switch
    {
        "png" => Header(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A),
        "jpg" or "jpeg" => Header(0xFF, 0xD8, 0xFF, 0xE0),
        "webp" => Ascii("RIFF....WEBP...."),
        "pdf" => Ascii("%PDF-1.7\n"),
        "mp4" or "m4a" => Ascii("....ftypisom"),
        "webm" => Header(0x1A, 0x45, 0xDF, 0xA3),
        "mp3" => Ascii("ID3"),
        "ogg" => Ascii("OggS"),
        "zip" or "docx" or "xlsx" or "pptx" => Header(0x50, 0x4B, 0x03, 0x04),
        "doc" or "ppt" => Header(0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1),
        _ => throw new ArgumentOutOfRangeException(nameof(extension))
    };
}
