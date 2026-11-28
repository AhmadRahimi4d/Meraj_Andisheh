using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>پسوندهای مجاز و ممنوع طبق جدول ۳.۴ سند، و پاک‌سازی نام اصلی فایل.</summary>
public class FileTypeRulesTests
{
    [Theory]
    [InlineData("mp4", UploadCategory.Video)]
    [InlineData("webm", UploadCategory.Video)]
    [InlineData("mp3", UploadCategory.Audio)]
    [InlineData("m4a", UploadCategory.Audio)]
    [InlineData("ogg", UploadCategory.Audio)]
    [InlineData("png", UploadCategory.Image)]
    [InlineData("jpg", UploadCategory.Image)]
    [InlineData("jpeg", UploadCategory.Image)]
    [InlineData("webp", UploadCategory.Image)]
    [InlineData("pdf", UploadCategory.Document)]
    [InlineData("doc", UploadCategory.Document)]
    [InlineData("docx", UploadCategory.Document)]
    [InlineData("xlsx", UploadCategory.Document)]
    [InlineData("ppt", UploadCategory.Presentation)]
    [InlineData("pptx", UploadCategory.Presentation)]
    [InlineData("zip", UploadCategory.Archive)]
    public void AllowedExtensions_MatchSpecTable(string extension, UploadCategory expected)
    {
        Assert.True(FileTypeRules.TryGet(extension, out var category, out var mime));
        Assert.Equal(expected, category);
        Assert.False(string.IsNullOrWhiteSpace(mime));
    }

    [Fact]
    public void AllowedList_HasExactlyTheSpecExtensions()
    {
        var expected = new[]
        {
            "mp4", "webm", "mp3", "m4a", "ogg", "png", "jpg", "jpeg", "webp",
            "pdf", "doc", "docx", "xlsx", "ppt", "pptx", "zip"
        };

        Assert.Equal(expected.OrderBy(e => e), FileTypeRules.AllowedExtensions.OrderBy(e => e));
    }

    [Theory]
    [InlineData("exe")]
    [InlineData("bat")]
    [InlineData("cmd")]
    [InlineData("ps1")]
    [InlineData("js")]
    [InlineData("vbs")]
    [InlineData("msi")]
    [InlineData("dll")]
    [InlineData("html")]
    [InlineData("svg")]
    public void ForbiddenExtensions_FromSpec_AreForbiddenAndNeverAllowed(string extension)
    {
        Assert.True(FileTypeRules.IsForbidden(extension));
        Assert.False(FileTypeRules.IsAllowed(extension));
    }

    [Fact]
    public void NoExtension_IsBothAllowedAndForbiddenNowhere()
    {
        foreach (var extension in FileTypeRules.AllowedExtensions)
        {
            Assert.False(FileTypeRules.IsForbidden(extension));
        }
    }

    [Theory]
    [InlineData("report.PDF", "pdf")]
    [InlineData("photo.JpEg", "jpeg")]
    [InlineData("a.b.c.zip", "zip")]
    [InlineData("گزارش سالانه.docx", "docx")]
    public void NormalizeExtension_LowercasesAndTakesLastPart(string fileName, string expected)
    {
        Assert.Equal(expected, FileTypeRules.NormalizeExtension(fileName));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("noextension")]
    [InlineData("trailingdot.")]
    public void NormalizeExtension_ReturnsNullWithoutExtension(string? fileName)
    {
        Assert.Null(FileTypeRules.NormalizeExtension(fileName));
    }

    [Fact]
    public void PublicImages_AreOnlyRasterImages_AndNeverSvg()
    {
        Assert.Equal(new[] { "png", "jpg", "jpeg", "webp" }, FileTypeRules.PublicImageExtensions);
        Assert.False(FileTypeRules.IsPublicImage("svg"));
        Assert.False(FileTypeRules.IsPublicImage("pdf"));
    }

    [Theory]
    [InlineData(@"C:\Users\x\Desktop\report.pdf", "report.pdf")]
    [InlineData("/home/x/report.pdf", "report.pdf")]
    [InlineData("  report.pdf  ", "report.pdf")]
    [InlineData("re\u0000po\u0007rt.pdf", "report.pdf")]
    public void Sanitize_KeepsOnlyTheFileName(string input, string expected)
    {
        Assert.Equal(expected, OriginalFileNameRules.Sanitize(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("..")]
    [InlineData("folder/")]
    public void Sanitize_ReturnsNullWhenNothingUsableRemains(string? input)
    {
        Assert.Null(OriginalFileNameRules.Sanitize(input));
    }

    [Fact]
    public void Sanitize_TruncatesLongNames_ButKeepsTheExtension()
    {
        var name = new string('a', 400) + ".pdf";

        var result = OriginalFileNameRules.Sanitize(name);

        Assert.NotNull(result);
        Assert.Equal(OriginalFileNameRules.MaxLength, result!.Length);
        Assert.EndsWith(".pdf", result);
    }
}
