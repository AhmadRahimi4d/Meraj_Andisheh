using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>فایل اصلی باید با قالب محتوا بخواند و پیش‌نمایش فقط PDF است (بخش‌های ۳.۴ و ۳.۵).</summary>
public class ContentFileRulesTests
{
    [Theory]
    [InlineData(ContentFormat.Video, UploadCategory.Video, "mp4", true)]
    [InlineData(ContentFormat.Video, UploadCategory.Image, "png", false)]
    [InlineData(ContentFormat.Video, UploadCategory.Audio, "mp3", false)]
    [InlineData(ContentFormat.Film, UploadCategory.Video, "webm", true)]
    [InlineData(ContentFormat.Audio, UploadCategory.Audio, "m4a", true)]
    [InlineData(ContentFormat.Audio, UploadCategory.Video, "mp4", false)]
    [InlineData(ContentFormat.Image, UploadCategory.Image, "jpg", true)]
    [InlineData(ContentFormat.Image, UploadCategory.Document, "pdf", false)]
    [InlineData(ContentFormat.Pdf, UploadCategory.Document, "pdf", true)]
    [InlineData(ContentFormat.Pdf, UploadCategory.Document, "docx", false)]
    [InlineData(ContentFormat.Presentation, UploadCategory.Presentation, "pptx", true)]
    [InlineData(ContentFormat.Presentation, UploadCategory.Document, "pdf", false)]
    [InlineData(ContentFormat.Document, UploadCategory.Document, "docx", true)]
    [InlineData(ContentFormat.Document, UploadCategory.Document, "xlsx", true)]
    [InlineData(ContentFormat.Document, UploadCategory.Video, "mp4", false)]
    [InlineData(ContentFormat.Book, UploadCategory.Document, "pdf", true)]
    [InlineData(ContentFormat.Book, UploadCategory.Archive, "zip", false)]
    [InlineData(ContentFormat.Article, UploadCategory.Video, "mp4", true)]
    [InlineData(ContentFormat.Article, UploadCategory.Archive, "zip", true)]
    public void MainFile_MustMatchTheFormat(ContentFormat format, UploadCategory category, string extension, bool expected)
    {
        Assert.Equal(expected, ContentFileRules.IsMainFileAllowed(format, category, extension));
    }

    [Theory]
    [InlineData("pdf", true)]
    [InlineData("pptx", false)]
    [InlineData("png", false)]
    public void Preview_IsOnlyPdf(string extension, bool expected)
    {
        Assert.Equal(expected, ContentFileRules.IsPreviewFileAllowed(extension));
    }
}
