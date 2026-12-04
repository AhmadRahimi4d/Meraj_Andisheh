using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۴: کدام فایل‌ها دکمه‌ی دانلود دارند و کدام درخواست «دانلود تازه» است.</summary>
public class DownloadRulesTests
{
    private static ContentFileView File(
        int id, FileKind kind = FileKind.Main, StorageType storage = StorageType.Local,
        bool downloadable = true, string? key = "default", int sort = 0)
        => new(id, kind, storage,
            key == "default" ? $"files/2026/12/{id:x32}.docx" : key,
            storage == StorageType.External ? "https://example.org/a" : null,
            "a.docx", "application/octet-stream", 100, downloadable, sort);

    [Fact]
    public void MainAndAttachment_AreDownloadable()
    {
        Assert.True(DownloadRules.IsDownloadable(File(1)));
        Assert.True(DownloadRules.IsDownloadable(File(2, FileKind.Attachment)));
    }

    [Fact]
    public void PreviewExternalFlagOffAndBadKey_AreNotDownloadable()
    {
        Assert.False(DownloadRules.IsDownloadable(File(1, FileKind.Preview)));
        Assert.False(DownloadRules.IsDownloadable(File(2, storage: StorageType.External, key: null)));
        Assert.False(DownloadRules.IsDownloadable(File(3, downloadable: false)));
        Assert.False(DownloadRules.IsDownloadable(File(4, key: null)));
        Assert.False(DownloadRules.IsDownloadable(File(5, key: "../x.docx")));
    }

    [Fact]
    public void DownloadableFiles_PutMainFirstThenAttachmentsBySortOrder()
    {
        var files = DownloadRules.DownloadableFiles(
        [
            File(1, FileKind.Attachment, sort: 2),
            File(2, FileKind.Preview),
            File(3, FileKind.Attachment, sort: 1),
            File(4, FileKind.Main, sort: 9),
            File(5, downloadable: false)
        ]);

        Assert.Equal([4, 3, 1], files.Select(f => f.Id).ToArray());
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("bytes=0-", true)]
    [InlineData("bytes=0-1023", true)]
    [InlineData("bytes=0-1,5-9", true)]
    [InlineData("bytes=1024-", false)]
    [InlineData("bytes=500-999", false)]
    [InlineData("bytes=-500", false)]
    [InlineData("items=5-9", true)]
    public void OnlyRequestsStartingAtByteZeroCountAsADownload(string? range, bool expected)
        => Assert.Equal(expected, DownloadCountingRules.IsStartOfDownload(range));
}
