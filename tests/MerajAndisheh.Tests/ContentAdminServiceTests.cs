using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>
/// مدیریت محتوا از پنل (مرحله‌ی ۹): ذخیره‌ی پیش‌نویس، پاک‌سازی متن، فایل‌ها و منابع، SearchText،
/// انتشار با قواعد ۳.۳، بایگانی و بازگرداندن به پیش‌نویس.
/// </summary>
public class ContentAdminServiceTests
{
    private const int Actor = 1;

    private static async Task<(ContentTestHarness Harness, SqliteTestDatabase Database)> StartAsync(int maxOtherMb = 100)
    {
        var database = new SqliteTestDatabase();
        var harness = new ContentTestHarness(database.CreateContext(), maxOtherMb);
        await harness.SeedAsync();
        return (harness, database);
    }

    // ------------------------------------------------------------ ذخیره‌ی پیش‌نویس

    [Fact]
    public async Task SaveComplete_CreatesADraft_WithAllFields()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        var request = h.CompleteArticle() with
        {
            ImpactLevelId = h.ImpactLevelId,
            IsFeatured = true,
            TagIds = [h.TagId],
            PersonIds = [h.PersonId],
            AgeGroupIds = [h.ChildAgeGroupId]
        };

        var result = await h.Service.SaveAsync(request, Actor);

        Assert.True(result.Succeeded);
        var model = (await h.Service.GetForEditAsync(result.Id!.Value))!;
        Assert.Equal("مسیر اقتصاد", model.Title);
        Assert.Equal("خلاصه‌ی مقاله", model.Summary);
        Assert.Equal(ContentFormat.Article, model.Format);
        Assert.Equal(ContentStatus.Draft, model.Status);
        Assert.Equal("مسیر-اقتصاد", model.Slug);
        Assert.Equal(12, model.ReadWatchMinutes);
        Assert.True(model.IsFeatured);
        Assert.Equal(h.ImpactLevelId, model.ImpactLevelId);
        Assert.Equal(new[] { h.TopicId }, model.TopicIds);
        Assert.Equal(new[] { h.TagId }, model.TagIds);
        Assert.Equal(new[] { h.PersonId }, model.PersonIds);
        Assert.Equal(new[] { h.ChildAgeGroupId }, model.AgeGroupIds);
        Assert.NotNull(model.ThumbnailUrl);
        Assert.StartsWith("/media/", model.ThumbnailUrl);
        var source = Assert.Single(model.Sources);
        Assert.Equal("کتاب نمونه", source.Title);
        Assert.Equal("https://example.org/book", source.Url);
        Assert.Equal("فصل ۲", source.Note);
    }

    [Fact]
    public async Task Slug_IsMadeFromTheTitle_StaysStableOnRename_AndDuplicatesGetANumber()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        var first = (await h.Service.SaveAsync(ContentTestHarness.TitleOnly("مسیر اقتصاد"), Actor)).Id!.Value;
        var second = (await h.Service.SaveAsync(ContentTestHarness.TitleOnly("مسیر اقتصاد"), Actor)).Id!.Value;

        Assert.Equal("مسیر-اقتصاد", (await h.Service.GetForEditAsync(first))!.Slug);
        Assert.Equal("مسیر-اقتصاد-2", (await h.Service.GetForEditAsync(second))!.Slug);

        await h.Service.SaveAsync(ContentTestHarness.TitleOnly("عنوان تازه") with { Id = first }, Actor);

        var renamed = (await h.Service.GetForEditAsync(first))!;
        Assert.Equal("عنوان تازه", renamed.Title);
        Assert.Equal("مسیر-اقتصاد", renamed.Slug);
    }

    [Fact]
    public async Task Body_IsSanitizedBeforeSaving()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        var request = ContentTestHarness.TitleOnly("مقاله") with
        {
            Body = "<p>متن امن</p><script>alert('x')</script><img src=x onerror=alert(1)>"
        };

        var id = (await h.Service.SaveAsync(request, Actor)).Id!.Value;

        var body = (await h.Service.GetForEditAsync(id))!.Body!;
        Assert.DoesNotContain("<script", body);
        Assert.DoesNotContain("onerror", body);
        Assert.DoesNotContain("alert", body);
        Assert.Contains("متن امن", body);
    }

    [Fact]
    public async Task SearchText_IsNormalized_AndCoversTitleBodyAndRelatedNames()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        var request = h.CompleteArticle() with
        {
            Title = "كتاب ۱۲ روزه",
            Body = "<p>می‌شود</p><script>secret()</script>",
            TagIds = [h.TagId],
            PersonIds = [h.PersonId]
        };

        var id = (await h.Service.SaveAsync(request, Actor)).Id!.Value;

        var text = Db(h).ContentItems.Single(c => c.Id == id).SearchText;
        Assert.Contains("کتاب 12 روزه", text);        // ك→ک و ارقام لاتین
        Assert.Contains("میشود", text);                // نیم‌فاصله حذف می‌شود
        Assert.Contains("تاریخ", text);                // نام موضوع
        Assert.Contains("کتاب", text);                 // برچسب
        Assert.Contains("استاد نمونه", text);          // شخصیت
        Assert.Contains("کتاب نمونه", text);           // عنوان منبع
        Assert.DoesNotContain("secret", text);         // محتوای اسکریپت
    }

    [Fact]
    public async Task InvalidIds_AreIgnored_AndRelationsSyncOnUpdate()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        var id = (await h.Service.SaveAsync(h.CompleteArticle() with { TopicIds = [h.TopicId, 9999], TagIds = [8888] }, Actor)).Id!.Value;
        Assert.Equal(new[] { h.TopicId }, (await h.Service.GetForEditAsync(id))!.TopicIds);
        Assert.Empty((await h.Service.GetForEditAsync(id))!.TagIds);

        // تغییر موضوع و افزودن برچسب و رده‌ی هدف
        await h.Service.SaveAsync(ContentTestHarness.TitleOnly("مسیر اقتصاد") with
        {
            Id = id, TopicIds = [h.SecondTopicId], TagIds = [h.TagId], AgeGroupIds = [h.AdultAgeGroupId]
        }, Actor);

        var model = (await h.Service.GetForEditAsync(id))!;
        Assert.Equal(new[] { h.SecondTopicId }, model.TopicIds);
        Assert.Equal(new[] { h.TagId }, model.TagIds);
        Assert.Equal(new[] { h.AdultAgeGroupId }, model.AgeGroupIds);

        // خالی‌کردن همه
        await h.Service.SaveAsync(ContentTestHarness.TitleOnly("مسیر اقتصاد") with { Id = id }, Actor);
        var cleared = (await h.Service.GetForEditAsync(id))!;
        Assert.Empty(cleared.TopicIds);
        Assert.Empty(cleared.TagIds);
        Assert.Empty(cleared.AgeGroupIds);
    }

    [Fact]
    public async Task InputProblems_AreRejectedWithClearErrors()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var ok = ContentTestHarness.TitleOnly();

        Assert.Equal(ContentSaveError.TitleRequired, (await h.Service.SaveAsync(ok with { Title = "  " }, Actor)).Error);
        var tooLong = await h.Service.SaveAsync(ok with { Title = new string('ا', 201) }, Actor);
        Assert.Equal(ContentSaveError.TitleTooLong, tooLong.Error);
        Assert.Equal(200, tooLong.Argument);
        Assert.Equal(ContentSaveError.SummaryTooLong, (await h.Service.SaveAsync(ok with { Summary = new string('ب', 601) }, Actor)).Error);
        Assert.Equal(ContentSaveError.FormatRequired, (await h.Service.SaveAsync(ok with { Format = null }, Actor)).Error);
        Assert.Equal(ContentSaveError.FormatRequired, (await h.Service.SaveAsync(ok with { Format = (ContentFormat)99 }, Actor)).Error);
        Assert.Equal(ContentSaveError.BodyTooLong, (await h.Service.SaveAsync(ok with { Body = new string('x', 500_001) }, Actor)).Error);
        Assert.Equal(ContentSaveError.ReadWatchInvalid, (await h.Service.SaveAsync(ok with { ReadWatchMinutes = -1 }, Actor)).Error);
        Assert.Equal(ContentSaveError.ReadWatchInvalid, (await h.Service.SaveAsync(ok with { ReadWatchMinutes = 10_001 }, Actor)).Error);
        Assert.Equal(ContentSaveError.ImpactLevelNotFound, (await h.Service.SaveAsync(ok with { ImpactLevelId = 777 }, Actor)).Error);
        Assert.Equal(ContentSaveError.NotFound, (await h.Service.SaveAsync(ok with { Id = 4040 }, Actor)).Error);
        Assert.Equal(0, Db(h).ContentItems.Count());
    }

    // ------------------------------------------------------------ منابع

    [Fact]
    public async Task Sources_BlankRowsAreIgnored_AndOrderIsKept_AndUpdateReplacesThem()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        var request = ContentTestHarness.TitleOnly("مقاله") with
        {
            Sources =
            [
                new ContentSourceInput("منبع دوم", null, null),
                new ContentSourceInput(" ", "", "  "),
                new ContentSourceInput("منبع اول", "https://example.org/a", "توضیح")
            ]
        };

        var id = (await h.Service.SaveAsync(request, Actor)).Id!.Value;

        Assert.Equal(new[] { "منبع دوم", "منبع اول" }, (await h.Service.GetForEditAsync(id))!.Sources.Select(s => s.Title));

        await h.Service.SaveAsync(request with { Id = id, Sources = [new ContentSourceInput("فقط این", null, null)] }, Actor);

        Assert.Equal(new[] { "فقط این" }, (await h.Service.GetForEditAsync(id))!.Sources.Select(s => s.Title));
    }

    [Fact]
    public async Task SourceProblems_AreRejected()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var ok = ContentTestHarness.TitleOnly();

        Assert.Equal(ContentSaveError.SourceTitleRequired,
            (await h.Service.SaveAsync(ok with { Sources = [new ContentSourceInput(null, "https://example.org", null)] }, Actor)).Error);
        Assert.Equal(ContentSaveError.SourceTitleRequired,
            (await h.Service.SaveAsync(ok with { Sources = [new ContentSourceInput("", null, "فقط توضیح")] }, Actor)).Error);
        Assert.Equal(ContentSaveError.SourceTitleTooLong,
            (await h.Service.SaveAsync(ok with { Sources = [new ContentSourceInput(new string('ا', 301), null, null)] }, Actor)).Error);
        Assert.Equal(ContentSaveError.SourceNoteTooLong,
            (await h.Service.SaveAsync(ok with { Sources = [new ContentSourceInput("منبع", null, new string('ب', 501))] }, Actor)).Error);
        Assert.Equal(ContentSaveError.SourceUrlInvalid,
            (await h.Service.SaveAsync(ok with { Sources = [new ContentSourceInput("منبع", "javascript:alert(1)", null)] }, Actor)).Error);
        Assert.Equal(0, Db(h).ContentItems.Count());
    }

    // ------------------------------------------------------------ فایل‌ها

    [Fact]
    public async Task MainFileUpload_ForAVideo_IsStoredPrivately()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        var request = ContentTestHarness.TitleOnly("ویدیو", ContentFormat.Video) with { NewFile = ContentTestHarness.Mp4(), NewFileKind = FileKind.Main };

        var id = (await h.Service.SaveAsync(request, Actor)).Id!.Value;

        var file = Assert.Single((await h.Service.GetForEditAsync(id))!.Files);
        Assert.Equal(FileKind.Main, file.Kind);
        Assert.Equal(StorageType.Local, file.StorageType);
        Assert.Equal("clip.mp4", file.OriginalFileName);
        Assert.Equal("video/mp4", file.MimeType);
        Assert.Equal(64, file.SizeBytes);
        Assert.True(file.IsDownloadable);
        var stored = Db(h).ContentItems.Single(c => c.Id == id).Files.Single();
        Assert.StartsWith("files/", stored.StorageKey);
        Assert.True(await h.Storage.ExistsAsync(stored.StorageKey!));
    }

    [Fact]
    public async Task MainFile_MustMatchTheFormat()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        var imageAsVideoMain = ContentTestHarness.TitleOnly("ویدیو", ContentFormat.Video) with
        {
            NewFile = ContentTestHarness.Png("pic.png"), NewFileKind = FileKind.Main
        };

        var result = await h.Service.SaveAsync(imageAsVideoMain, Actor);

        Assert.Equal(ContentSaveError.MainFileTypeMismatch, result.Error);
        Assert.Equal(0, h.FilesOnDisk());
        Assert.Equal(0, Db(h).ContentItems.Count());
    }

    [Fact]
    public async Task Preview_MustBePdf_AndAttachmentsAcceptAnyAllowedType()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var presentation = ContentTestHarness.TitleOnly("اسلاید", ContentFormat.Presentation);

        var badPreview = await h.Service.SaveAsync(presentation with { NewFile = ContentTestHarness.Png("a.png"), NewFileKind = FileKind.Preview }, Actor);
        Assert.Equal(ContentSaveError.PreviewMustBePdf, badPreview.Error);

        var goodPreview = await h.Service.SaveAsync(presentation with { NewFile = ContentTestHarness.Pdf(), NewFileKind = FileKind.Preview }, Actor);
        Assert.True(goodPreview.Succeeded);
        var preview = Assert.Single((await h.Service.GetForEditAsync(goodPreview.Id!.Value))!.Files);
        Assert.Equal(FileKind.Preview, preview.Kind);
        Assert.False(preview.IsDownloadable); // پیش‌نمایش برای نمایش است، نه دانلود

        var attachment = await h.Service.SaveAsync(ContentTestHarness.TitleOnly("با پیوست") with { NewFile = ContentTestHarness.Png("pic.png"), NewFileKind = FileKind.Attachment }, Actor);
        Assert.True(attachment.Succeeded);
    }

    [Fact]
    public async Task ReplacingTheMainFile_DeletesTheOldOne_ButAttachmentsAccumulate()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(ContentTestHarness.TitleOnly("ویدیو", ContentFormat.Video) with { NewFile = ContentTestHarness.Mp4("one.mp4") }, Actor)).Id!.Value;
        var oldKey = Db(h).ContentItems.Single(c => c.Id == id).Files.Single().StorageKey!;

        await h.Service.SaveAsync(ContentTestHarness.TitleOnly("ویدیو", ContentFormat.Video) with { Id = id, NewFile = ContentTestHarness.Mp4("two.mp4") }, Actor);

        var files = (await h.Service.GetForEditAsync(id))!.Files;
        Assert.Equal(new[] { "two.mp4" }, files.Select(f => f.OriginalFileName));
        Assert.False(await h.Storage.ExistsAsync(oldKey));
        Assert.Equal(1, h.FilesOnDisk());

        await h.Service.SaveAsync(ContentTestHarness.TitleOnly("ویدیو", ContentFormat.Video) with { Id = id, NewFile = ContentTestHarness.Pdf("a.pdf"), NewFileKind = FileKind.Attachment }, Actor);
        await h.Service.SaveAsync(ContentTestHarness.TitleOnly("ویدیو", ContentFormat.Video) with { Id = id, NewFile = ContentTestHarness.Pdf("b.pdf"), NewFileKind = FileKind.Attachment }, Actor);

        Assert.Equal(3, (await h.Service.GetForEditAsync(id))!.Files.Count);
    }

    [Fact]
    public async Task RemovingAFile_DeletesItFromDisk_AndDownloadFlagCanBeChanged()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(ContentTestHarness.TitleOnly("مقاله") with { NewFile = ContentTestHarness.Pdf("a.pdf"), NewFileKind = FileKind.Attachment }, Actor)).Id!.Value;
        var file = Assert.Single((await h.Service.GetForEditAsync(id))!.Files);

        await h.Service.SaveAsync(ContentTestHarness.TitleOnly("مقاله") with { Id = id, FileSettings = [new ContentFileSetting(file.Id, false)] }, Actor);
        Assert.False(Assert.Single((await h.Service.GetForEditAsync(id))!.Files).IsDownloadable);

        await h.Service.SaveAsync(ContentTestHarness.TitleOnly("مقاله") with { Id = id, RemoveFileIds = [file.Id] }, Actor);

        Assert.Empty((await h.Service.GetForEditAsync(id))!.Files);
        Assert.Equal(0, h.FilesOnDisk());
    }

    [Fact]
    public async Task ExternalLink_IsStoredWithoutUpload_AndHasNoDownload()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        var request = ContentTestHarness.TitleOnly("ویدیو", ContentFormat.Video) with
        {
            ExternalUrl = "https://www.aparat.com/v/abc123", ExternalKind = FileKind.Main
        };

        var id = (await h.Service.SaveAsync(request, Actor)).Id!.Value;

        var file = Assert.Single((await h.Service.GetForEditAsync(id))!.Files);
        Assert.Equal(StorageType.External, file.StorageType);
        Assert.Equal(FileKind.Main, file.Kind);
        Assert.Equal("https://www.aparat.com/v/abc123", file.ExternalUrl);
        Assert.Equal("www.aparat.com", file.OriginalFileName);
        Assert.False(file.IsDownloadable);
        Assert.Equal(0, h.FilesOnDisk());

        // پرچم دانلود برای لینک خارجی هرگز روشن نمی‌شود
        await h.Service.SaveAsync(ContentTestHarness.TitleOnly("ویدیو", ContentFormat.Video) with { Id = id, FileSettings = [new ContentFileSetting(file.Id, true)] }, Actor);
        Assert.False(Assert.Single((await h.Service.GetForEditAsync(id))!.Files).IsDownloadable);
    }

    [Fact]
    public async Task ExternalLinkProblems_AreRejected()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var ok = ContentTestHarness.TitleOnly("ویدیو", ContentFormat.Video);

        Assert.Equal(ContentSaveError.ExternalUrlInvalid, (await h.Service.SaveAsync(ok with { ExternalUrl = "not a url" }, Actor)).Error);
        Assert.Equal(ContentSaveError.ExternalUrlInvalid, (await h.Service.SaveAsync(ok with { ExternalUrl = "javascript:alert(1)" }, Actor)).Error);
        Assert.Equal(ContentSaveError.ExternalUrlInvalid,
            (await h.Service.SaveAsync(ok with { ExternalUrl = "https://example.org/", ExternalKind = FileKind.Preview }, Actor)).Error);
        Assert.Equal(ContentSaveError.MainFileConflict,
            (await h.Service.SaveAsync(ok with
            {
                NewFile = ContentTestHarness.Mp4(), NewFileKind = FileKind.Main,
                ExternalUrl = "https://example.org/", ExternalKind = FileKind.Main
            }, Actor)).Error);
        Assert.Equal(0, h.FilesOnDisk());
    }

    [Fact]
    public async Task InvalidThumbnailOrFile_IsRejected_AndNothingIsLeftOnDisk()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        var badThumbnail = await h.Service.SaveAsync(ContentTestHarness.TitleOnly() with { Thumbnail = ContentTestHarness.Exe("x.png") }, Actor);
        Assert.Equal(ContentSaveError.ThumbnailInvalid, badThumbnail.Error);
        Assert.Equal(UploadError.SignatureMismatch, badThumbnail.UploadError);

        // تصویر شاخص خوب، ولی فایل بد: تصویر شاخص هم نباید روی دیسک بماند
        var badFile = await h.Service.SaveAsync(ContentTestHarness.TitleOnly() with
        {
            Thumbnail = ContentTestHarness.Png(),
            NewFile = ContentTestHarness.Exe("setup.pdf"),
            NewFileKind = FileKind.Attachment
        }, Actor);
        Assert.Equal(ContentSaveError.FileInvalid, badFile.Error);
        Assert.Equal(UploadError.SignatureMismatch, badFile.UploadError);

        Assert.Equal(0, h.FilesOnDisk());
        Assert.Equal(0, Db(h).ContentItems.Count());
    }

    [Fact]
    public async Task ReplacingTheThumbnail_DeletesTheOldImage()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(h.CompleteArticle(), Actor)).Id!.Value;
        Assert.Equal(1, h.FilesOnDisk());

        await h.Service.SaveAsync(h.CompleteArticle(id) with { Thumbnail = ContentTestHarness.Png("new.png", 48) }, Actor);

        Assert.Equal(1, h.FilesOnDisk());
    }

    [Fact]
    public async Task EditingWithoutAThumbnail_KeepsTheCurrentOne()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(h.CompleteArticle(), Actor)).Id!.Value;
        var before = (await h.Service.GetForEditAsync(id))!.ThumbnailUrl;

        await h.Service.SaveAsync(h.CompleteArticle(id) with { Thumbnail = null, Title = "عنوان دیگر" }, Actor);

        Assert.Equal(before, (await h.Service.GetForEditAsync(id))!.ThumbnailUrl);
        Assert.Equal(1, h.FilesOnDisk());
    }

    // ------------------------------------------------------------ انتشار (معیارهای مرحله‌ی ۹)

    [Fact]
    public async Task CompleteArticle_CanBePublished()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(h.CompleteArticle(), Actor)).Id!.Value;

        var outcome = await h.Service.PublishAsync(id, Actor);

        Assert.True(outcome.Succeeded);
        var row = Assert.Single((await h.Service.SearchAsync(null, null, 1, 10)).Items);
        Assert.Equal(ContentStatus.Published, row.Status);
        Assert.NotNull(row.PublishedAt);
    }

    [Fact]
    public async Task ArticleWithoutASource_IsRejected_WithTheNoSourceError()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(h.CompleteArticle() with { Sources = [] }, Actor)).Id!.Value;

        var outcome = await h.Service.PublishAsync(id, Actor);

        Assert.False(outcome.Succeeded);
        Assert.Null(outcome.Error);
        Assert.Equal(new[] { PublishError.SourceRequired }, outcome.Errors);
        Assert.Equal(ContentStatus.Draft, Assert.Single((await h.Service.SearchAsync(null, null, 1, 10)).Items).Status);
    }

    [Fact]
    public async Task VideoWithAnExternalAparatLink_AndOneSource_CanBePublishedWithoutUpload()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var request = h.CompleteArticle() with
        {
            Title = "ویدیوی آپارات",
            Format = ContentFormat.Video,
            Body = null,
            ExternalUrl = "https://www.aparat.com/v/abc123",
            ExternalKind = FileKind.Main
        };
        var id = (await h.Service.SaveAsync(request, Actor)).Id!.Value;

        var outcome = await h.Service.PublishAsync(id, Actor);

        Assert.True(outcome.Succeeded);
        Assert.Equal(1, h.FilesOnDisk()); // فقط تصویر شاخص؛ خود ویدیو آپلود نشده
    }

    [Fact]
    public async Task VideoWithoutFileOrLink_IsRejected()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(h.CompleteArticle() with { Format = ContentFormat.Video, Body = null }, Actor)).Id!.Value;

        var outcome = await h.Service.PublishAsync(id, Actor);

        Assert.Equal(new[] { PublishError.MainFileOrLinkRequired }, outcome.Errors);
    }

    [Fact]
    public async Task IncompleteDraft_ReportsEveryMissingCondition_AndStaysADraft()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(ContentTestHarness.TitleOnly("ناقص"), Actor)).Id!.Value;

        var outcome = await h.Service.PublishAsync(id, Actor);

        Assert.False(outcome.Succeeded);
        Assert.Equal(
            new[] { PublishError.SummaryRequired, PublishError.TopicRequired, PublishError.SourceRequired, PublishError.ArticleBodyRequired, PublishError.ThumbnailRequired }.OrderBy(e => e),
            outcome.Errors.OrderBy(e => e));
        Assert.Equal(ContentStatus.Draft, (await h.Service.SearchAsync(null, null, 1, 10)).Items.Single().Status);
    }

    [Fact]
    public async Task Publishing_KeepsTheFirstPublishDate_AndIsIdempotent()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(h.CompleteArticle(), Actor)).Id!.Value;
        await h.Service.PublishAsync(id, Actor);
        var firstPublish = (await h.Service.SearchAsync(null, null, 1, 10)).Items.Single().PublishedAt;

        h.Clock.Advance(TimeSpan.FromDays(3));
        await h.Service.MoveToDraftAsync(id, Actor);
        var again = await h.Service.PublishAsync(id, Actor);
        var twice = await h.Service.PublishAsync(id, Actor);

        Assert.True(again.Succeeded);
        Assert.True(twice.Succeeded);
        Assert.Equal(firstPublish, (await h.Service.SearchAsync(null, null, 1, 10)).Items.Single().PublishedAt);
    }

    [Fact]
    public async Task UnknownContent_CannotBePublishedOrMoved()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        Assert.Equal(ContentSaveError.NotFound, (await h.Service.PublishAsync(404, Actor)).Error);
        Assert.Equal(ContentSaveError.NotFound, (await h.Service.ArchiveAsync(404, Actor)).Error);
        Assert.Equal(ContentSaveError.NotFound, (await h.Service.MoveToDraftAsync(404, Actor)).Error);
    }

    // ------------------------------------------------------------ بایگانی

    [Fact]
    public async Task Archive_HidesFromTheSite_ButStaysInThePanel()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(h.CompleteArticle(), Actor)).Id!.Value;
        await h.Service.PublishAsync(id, Actor);

        var archived = await h.Service.ArchiveAsync(id, Actor);

        Assert.True(archived.Succeeded);
        var inPanel = (await h.Service.SearchAsync(null, null, 1, 10)).Items.Single();
        Assert.Equal(ContentStatus.Archived, inPanel.Status);
        Assert.Single((await h.Service.SearchAsync(null, ContentStatus.Archived, 1, 10)).Items);
        Assert.Empty((await h.Service.SearchAsync(null, ContentStatus.Published, 1, 10)).Items);
        Assert.NotNull(await h.Service.GetForEditAsync(id)); // حذف واقعی نداریم
    }

    [Fact]
    public async Task StatusChanges_FollowTheAllowedPaths()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(h.CompleteArticle(), Actor)).Id!.Value;

        Assert.Equal(ContentSaveError.InvalidStatus, (await h.Service.MoveToDraftAsync(id, Actor)).Error);  // پیش‌نویس است
        Assert.True((await h.Service.ArchiveAsync(id, Actor)).Succeeded);
        Assert.Equal(ContentSaveError.InvalidStatus, (await h.Service.ArchiveAsync(id, Actor)).Error);        // پیش‌تر بایگانی شده
        Assert.True((await h.Service.MoveToDraftAsync(id, Actor)).Succeeded);
        Assert.True((await h.Service.PublishAsync(id, Actor)).Succeeded);
        Assert.True((await h.Service.MoveToDraftAsync(id, Actor)).Succeeded);
    }

    [Fact]
    public async Task ArchivedContent_CanBeEditedAndPublishedAgain()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var id = (await h.Service.SaveAsync(h.CompleteArticle(), Actor)).Id!.Value;
        await h.Service.ArchiveAsync(id, Actor);

        Assert.True((await h.Service.SaveAsync(h.CompleteArticle(id) with { Thumbnail = null, Title = "ویرایش‌شده" }, Actor)).Succeeded);
        Assert.True((await h.Service.PublishAsync(id, Actor)).Succeeded);
    }

    // ------------------------------------------------------------ فهرست و جستجو

    [Fact]
    public async Task Search_FiltersByTitleAndStatus_PagesAndSortsByLastEdit()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;

        for (var i = 1; i <= 5; i++)
        {
            await h.Service.SaveAsync(ContentTestHarness.TitleOnly($"مقاله {i}"), Actor);
            h.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        var published = (await h.Service.SaveAsync(h.CompleteArticle() with { Title = "منتشرشده" }, Actor)).Id!.Value;
        await h.Service.PublishAsync(published, Actor);

        var all = await h.Service.SearchAsync(null, null, 1, 4);
        var secondPage = await h.Service.SearchAsync(null, null, 2, 4);
        var byTitle = await h.Service.SearchAsync("مقاله", null, 1, 10);
        var byStatus = await h.Service.SearchAsync(null, ContentStatus.Published, 1, 10);

        Assert.Equal(6, all.TotalCount);
        Assert.Equal(4, all.Items.Count);
        Assert.Equal(2, secondPage.Items.Count);
        Assert.Equal(5, byTitle.TotalCount);
        Assert.Equal("منتشرشده", Assert.Single(byStatus.Items).Title);
        Assert.Equal(all.Items.OrderByDescending(r => r.UpdatedAt).Select(r => r.Id), all.Items.Select(r => r.Id));
    }

    [Fact]
    public async Task OptionsService_ListsTopicsTree_AndAllChoices()
    {
        var (h, database) = await StartAsync();
        using var _ = database; using var __ = h;
        var child = new Topic { Name = "ایران معاصر", Slug = "iran", ParentId = h.TopicId };
        h.Db.Topics.Add(child);
        await h.Db.SaveChangesAsync();

        var options = await new ContentOptionsService(h.Db).GetAsync();

        Assert.Equal(new[] { "تاریخ", "ایران معاصر", "رسانه" }, options.Topics.Select(t => t.Name));
        Assert.Equal(new[] { 0, 1, 0 }, options.Topics.Select(t => t.Depth));
        Assert.Single(options.Tags);
        Assert.Single(options.People);
        Assert.Single(options.ImpactLevels);
        Assert.Equal(2, options.AgeGroups.Count);
    }

    private static MerajAndisheh.Infrastructure.Data.AppDbContext Db(ContentTestHarness harness) => harness.Db;
}
