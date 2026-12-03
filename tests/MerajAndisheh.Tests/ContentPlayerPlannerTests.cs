using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۳: انتخاب پخش‌کننده بر اساس نوع فایل (جدول ۳.۵).</summary>
public class ContentPlayerPlannerTests
{
    private static ContentFileView Local(int id, string extension, FileKind kind = FileKind.Main, int sort = 0, string? name = null)
        => new(id, kind, StorageType.Local, $"files/2026/12/{id:x32}.{extension}", null,
            name ?? $"file.{extension}", "application/octet-stream", 1000, true, sort);

    private static ContentFileView External(int id, string url, FileKind kind = FileKind.Main)
        => new(id, kind, StorageType.External, null, url, "link", "text/html", null, false, 0);

    [Theory]
    [InlineData("mp4", PlayerKind.Video)]
    [InlineData("webm", PlayerKind.Video)]
    [InlineData("mp3", PlayerKind.Audio)]
    [InlineData("m4a", PlayerKind.Audio)]
    [InlineData("ogg", PlayerKind.Audio)]
    [InlineData("png", PlayerKind.Image)]
    [InlineData("jpg", PlayerKind.Image)]
    [InlineData("webp", PlayerKind.Image)]
    [InlineData("pdf", PlayerKind.Pdf)]
    [InlineData("docx", PlayerKind.FileInfo)]
    [InlineData("xlsx", PlayerKind.FileInfo)]
    [InlineData("pptx", PlayerKind.FileInfo)]
    [InlineData("zip", PlayerKind.FileInfo)]
    public void PlayerIsChosenByFileType(string extension, PlayerKind expected)
    {
        var plan = ContentPlayerPlanner.Plan([Local(1, extension)]);

        Assert.Equal(expected, plan.Kind);
        Assert.Equal(expected is PlayerKind.FileInfo ? null : 1, plan.File?.Id);
    }

    [Fact]
    public void ArticleWithoutFiles_HasNoPlayer() => Assert.Equal(PlayerKind.None, ContentPlayerPlanner.Plan([]).Kind);

    [Fact]
    public void OnlyAttachmentsOrPreviews_HaveNoPlayer()
        => Assert.Equal(PlayerKind.None, ContentPlayerPlanner.Plan([Local(1, "pdf", FileKind.Attachment), Local(2, "pdf", FileKind.Preview)]).Kind);

    [Fact]
    public void FirstMainFileBySortOrderDecides()
    {
        var plan = ContentPlayerPlanner.Plan([Local(1, "mp3", sort: 2), Local(2, "mp4", sort: 1)]);

        Assert.Equal(PlayerKind.Video, plan.Kind);
        Assert.Equal(2, plan.File!.Id);
    }

    [Fact]
    public void Presentation_WithPdfPreview_ShowsThePdfAndKeepsTheInfoCard()
    {
        var plan = ContentPlayerPlanner.Plan([Local(1, "pptx"), Local(2, "pdf", FileKind.Preview)]);

        Assert.Equal(PlayerKind.Pdf, plan.Kind);
        Assert.Equal(2, plan.File!.Id);
        Assert.Equal(1, plan.InfoFile!.Id);
    }

    [Fact]
    public void Presentation_WithoutPreview_ShowsTheInfoCard()
    {
        var plan = ContentPlayerPlanner.Plan([Local(1, "pptx")]);

        Assert.Equal(PlayerKind.FileInfo, plan.Kind);
        Assert.Equal(1, plan.InfoFile!.Id);
    }

    [Fact]
    public void ExternalAparat_IsEmbedded()
    {
        var plan = ContentPlayerPlanner.Plan([External(1, "https://www.aparat.com/v/AbC12")]);

        Assert.Equal(PlayerKind.Embed, plan.Kind);
        Assert.Equal("https://www.aparat.com/video/video/embed/videohash/AbC12/vt/frame", plan.EmbedUrl);
        Assert.Equal("https://www.aparat.com/v/AbC12", plan.ExternalUrl);
    }

    [Fact]
    public void ExternalOtherHost_IsOnlyAButton()
    {
        var plan = ContentPlayerPlanner.Plan([External(1, "https://www.youtube.com/watch?v=abc")]);

        Assert.Equal(PlayerKind.ExternalLink, plan.Kind);
        Assert.Null(plan.EmbedUrl);
    }

    [Fact]
    public void ExternalWithBadUrl_HasNoPlayer()
        => Assert.Equal(PlayerKind.None, ContentPlayerPlanner.Plan([External(1, "javascript:alert(1)")]).Kind);

    [Theory]
    [InlineData("mp4", true)]
    [InlineData("pdf", true)]
    [InlineData("png", true)]
    [InlineData("mp3", true)]
    [InlineData("docx", false)]
    [InlineData("pptx", false)]
    [InlineData("zip", false)]
    [InlineData("exe", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void OnlyMediaTypesAreStreamable(string? extension, bool expected)
        => Assert.Equal(expected, MediaPlayerRules.IsStreamable(extension));
}
