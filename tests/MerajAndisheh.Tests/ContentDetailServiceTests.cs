using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۳: صفحه‌ی جزئیات، محتوای مرتبط و فایل‌های قابل پخش روی دیتابیس (بخش‌های ۳.۲ و ۳.۵).</summary>
public class ContentDetailServiceTests
{
    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required ContentDetailService Service { get; init; }
        public required Dictionary<string, AgeGroupOption> Ages { get; init; }
        public required int CreatorId { get; init; }

        public AgeGroupOption Adult => Ages["adult"];
        public AgeGroupOption Child => Ages["child"];

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            Database.Dispose();
        }
    }

    private static async Task<Fixture> CreateAsync()
    {
        var database = new SqliteTestDatabase();
        var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var creatorId = await TaxonomyTestData.AddCreatorAsync(db);

        return new Fixture
        {
            Database = database,
            Db = db,
            Service = new ContentDetailService(db),
            Ages = await BrowseTestData.LoadAgeGroupsAsync(db),
            CreatorId = creatorId
        };
    }

    private static DateTime Day(int day) => new(2026, 11, day, 0, 0, 0, DateTimeKind.Utc);

    private static string Key(string extension, string area = "files") => $"{area}/2026/12/{Guid.NewGuid():N}.{extension}";

    private static async Task<ContentFile> AddFileAsync(
        Fixture f, int contentId, string? storageKey, FileKind kind = FileKind.Main,
        StorageType storage = StorageType.Local, string? externalUrl = null, int sort = 0)
    {
        var file = new ContentFile
        {
            ContentId = contentId,
            Kind = kind,
            StorageType = storage,
            StorageKey = storageKey,
            ExternalUrl = externalUrl,
            OriginalFileName = "original.bin",
            MimeType = "application/octet-stream",
            SizeBytes = 2048,
            SortOrder = sort
        };
        f.Db.ContentFiles.Add(file);
        await f.Db.SaveChangesAsync();
        return file;
    }

    // ---------- GetBySlugAsync ----------

    [Fact]
    public async Task PublishedContent_ReturnsEverythingThePageNeeds()
    {
        await using var f = await CreateAsync();
        var topic = await BrowseTestData.AddTopicAsync(f.Db, "تاریخ");
        var tagB = await BrowseTestData.AddTagAsync(f.Db, "ب برچسب");
        var tagA = await BrowseTestData.AddTagAsync(f.Db, "آ برچسب");
        var person = await BrowseTestData.AddPersonAsync(f.Db, "شخصیت");
        var impact = await BrowseTestData.AddImpactAsync(f.Db, "زیاد", 3);
        var content = await BrowseTestData.AddContentAsync(
            f.Db, f.CreatorId, "m1", "ویدیوی تاریخ", ContentFormat.Video, Day(1),
            topicIds: [topic.Id], tagIds: [tagB.Id, tagA.Id], personIds: [person.Id], impactId: impact.Id);

        f.Db.ContentSources.Add(new ContentSource { ContentId = content.Id, Title = "منبع دوم", SortOrder = 2 });
        f.Db.ContentSources.Add(new ContentSource { ContentId = content.Id, Title = "منبع اول", Url = "https://example.org/a", Note = "توضیح", SortOrder = 1 });
        await f.Db.SaveChangesAsync();
        var file = await AddFileAsync(f, content.Id, Key("mp4"));

        var detail = await f.Service.GetBySlugAsync("m1", f.Adult);

        Assert.NotNull(detail);
        Assert.Equal(content.Id, detail.Id);
        Assert.Equal("ویدیوی تاریخ", detail.Title);
        Assert.Equal(ContentFormat.Video, detail.Format);
        Assert.Equal("زیاد", detail.ImpactLevelName);
        Assert.Equal([topic.Id], detail.TopicIds.ToArray());
        Assert.Equal(["آ برچسب", "ب برچسب"], detail.Tags.Select(t => t.Name).ToArray());
        Assert.Equal(["شخصیت"], detail.People.Select(p => p.Name).ToArray());
        Assert.Equal(["منبع اول", "منبع دوم"], detail.Sources.Select(s => s.Title).ToArray());
        Assert.Equal("https://example.org/a", detail.Sources[0].Url);
        Assert.Equal(file.Id, Assert.Single(detail.Files).Id);
    }

    [Fact]
    public async Task DraftArchivedUnknownAndEmptySlugs_AreNotFound()
    {
        await using var f = await CreateAsync();
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "draft", "پیش‌نویس", ContentFormat.Article, Day(1), ContentStatus.Draft);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "archived", "بایگانی", ContentFormat.Article, Day(1), ContentStatus.Archived);

        Assert.Null(await f.Service.GetBySlugAsync("draft", f.Adult));
        Assert.Null(await f.Service.GetBySlugAsync("archived", f.Adult));
        Assert.Null(await f.Service.GetBySlugAsync("nope", f.Adult));
        Assert.Null(await f.Service.GetBySlugAsync("", f.Adult));
        Assert.Null(await f.Service.GetBySlugAsync(null, f.Adult));
    }

    [Fact]
    public async Task ChildCannotOpenContentThatDoesNotTargetChildren()
    {
        await using var f = await CreateAsync();
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "teen-only", "نوجوان", ContentFormat.Article, Day(1), ageGroupIds: [f.Ages["teen"].Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "for-all", "همه", ContentFormat.Article, Day(1));
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "for-child", "کودک", ContentFormat.Article, Day(1), ageGroupIds: [f.Child.Id]);

        Assert.Null(await f.Service.GetBySlugAsync("teen-only", f.Child));
        Assert.NotNull(await f.Service.GetBySlugAsync("for-all", f.Child));
        Assert.NotNull(await f.Service.GetBySlugAsync("for-child", f.Child));

        // رده‌های دیگر فیلتر سخت ندارند
        Assert.NotNull(await f.Service.GetBySlugAsync("teen-only", f.Adult));
    }

    // ---------- GetRelatedAsync ----------

    [Fact]
    public async Task Related_AreOrderedBySharedTopicsThenNewest_AndExcludeSelfDraftsAndUnrelated()
    {
        await using var f = await CreateAsync();
        var a = await BrowseTestData.AddTopicAsync(f.Db, "الف");
        var b = await BrowseTestData.AddTopicAsync(f.Db, "ب", sortOrder: 2);
        var self = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "self", "خود", ContentFormat.Article, Day(10), topicIds: [a.Id, b.Id]);

        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "r1", "دو مشترک قدیمی", ContentFormat.Article, Day(1), topicIds: [a.Id, b.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "r2", "یک مشترک", ContentFormat.Article, Day(5), topicIds: [a.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "r3", "یک مشترک جدیدتر", ContentFormat.Article, Day(6), topicIds: [b.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "r4", "بی‌ارتباط", ContentFormat.Article, Day(7));
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "r5", "پیش‌نویس", ContentFormat.Article, Day(8), ContentStatus.Draft, topicIds: [a.Id]);

        var related = await f.Service.GetRelatedAsync(self.Id, [a.Id, b.Id], f.Adult, 6);

        Assert.Equal(["r1", "r3", "r2"], related.Select(r => r.Slug).ToArray());
    }

    [Fact]
    public async Task Related_RespectsTheLimitAndTheChildFilter()
    {
        await using var f = await CreateAsync();
        var a = await BrowseTestData.AddTopicAsync(f.Db, "الف");
        var self = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "self", "خود", ContentFormat.Article, Day(10), topicIds: [a.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "x1", "یک", ContentFormat.Article, Day(1), topicIds: [a.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "x2", "دو", ContentFormat.Article, Day(2), topicIds: [a.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "x3", "سه نوجوان", ContentFormat.Article, Day(3), topicIds: [a.Id], ageGroupIds: [f.Ages["teen"].Id]);

        var adult = await f.Service.GetRelatedAsync(self.Id, [a.Id], f.Adult, 2);
        var child = await f.Service.GetRelatedAsync(self.Id, [a.Id], f.Child, 6);

        Assert.Equal(["x3", "x2"], adult.Select(r => r.Slug).ToArray());
        Assert.Equal(["x2", "x1"], child.Select(r => r.Slug).ToArray());
    }

    [Fact]
    public async Task Related_IsEmptyWithoutTopics()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "solo", "تنها", ContentFormat.Article, Day(1));

        Assert.Empty(await f.Service.GetRelatedAsync(content.Id, [], f.Adult, 6));
    }

    // ---------- FindStreamableFileAsync ----------

    [Fact]
    public async Task MainAndPreviewMediaFiles_AreStreamable_WithMimeTypeFromTheExtension()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "p", "ارائه", ContentFormat.Presentation, Day(1));
        var video = await AddFileAsync(f, content.Id, Key("mp4"));
        var preview = await AddFileAsync(f, content.Id, Key("pdf"), FileKind.Preview);

        var streamVideo = await f.Service.FindStreamableFileAsync(video.Id, f.Adult);
        var streamPreview = await f.Service.FindStreamableFileAsync(preview.Id, f.Adult);

        Assert.NotNull(streamVideo);
        Assert.Equal("video/mp4", streamVideo.MimeType);
        Assert.Equal(video.StorageKey, streamVideo.StorageKey);
        Assert.NotNull(streamPreview);
        Assert.Equal("application/pdf", streamPreview.MimeType);
    }

    [Theory]
    [InlineData("docx")]
    [InlineData("pptx")]
    [InlineData("xlsx")]
    [InlineData("zip")]
    public async Task NonMediaFiles_AreNeverStreamed(string extension)
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "d", "سند", ContentFormat.Document, Day(1));
        var file = await AddFileAsync(f, content.Id, Key(extension));

        Assert.Null(await f.Service.FindStreamableFileAsync(file.Id, f.Adult));
    }

    [Fact]
    public async Task AttachmentExternalMissingKeyAndSuspiciousKey_AreNotStreamed()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "x", "متفرقه", ContentFormat.Video, Day(1));

        var attachment = await AddFileAsync(f, content.Id, Key("mp4"), FileKind.Attachment);
        var external = await AddFileAsync(f, content.Id, null, storage: StorageType.External, externalUrl: "https://www.aparat.com/v/AbC12");
        var noKey = await AddFileAsync(f, content.Id, null);
        var traversal = await AddFileAsync(f, content.Id, "../secret.mp4");
        var publicArea = await AddFileAsync(f, content.Id, Key("mp4", "public"));

        Assert.Null(await f.Service.FindStreamableFileAsync(attachment.Id, f.Adult));
        Assert.Null(await f.Service.FindStreamableFileAsync(external.Id, f.Adult));
        Assert.Null(await f.Service.FindStreamableFileAsync(noKey.Id, f.Adult));
        Assert.Null(await f.Service.FindStreamableFileAsync(traversal.Id, f.Adult));
        Assert.Null(await f.Service.FindStreamableFileAsync(9999, f.Adult));

        // کلید عمومی الگوی معتبر دارد؛ فقط وقتی فایل اصلی همین محتوای منتشرشده باشد پخش می‌شود
        Assert.NotNull(await f.Service.FindStreamableFileAsync(publicArea.Id, f.Adult));
    }

    [Fact]
    public async Task FilesOfDraftArchivedOrChildHiddenContent_AreNotStreamed()
    {
        await using var f = await CreateAsync();
        var draft = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "draft", "پیش‌نویس", ContentFormat.Video, Day(1), ContentStatus.Draft);
        var archived = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "arch", "بایگانی", ContentFormat.Video, Day(1), ContentStatus.Archived);
        var teen = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "teen", "نوجوان", ContentFormat.Video, Day(1), ageGroupIds: [f.Ages["teen"].Id]);

        var draftFile = await AddFileAsync(f, draft.Id, Key("mp4"));
        var archivedFile = await AddFileAsync(f, archived.Id, Key("mp4"));
        var teenFile = await AddFileAsync(f, teen.Id, Key("mp4"));

        Assert.Null(await f.Service.FindStreamableFileAsync(draftFile.Id, f.Adult));
        Assert.Null(await f.Service.FindStreamableFileAsync(archivedFile.Id, f.Adult));
        Assert.Null(await f.Service.FindStreamableFileAsync(teenFile.Id, f.Child));
        Assert.NotNull(await f.Service.FindStreamableFileAsync(teenFile.Id, f.Adult));
    }
}
