using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Downloads;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۴: چه فایلی دانلود می‌شود و ثبت DownloadEvent (بخش‌های ۳.۶ و ۶.۵).</summary>
public class DownloadServiceTests
{
    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required FakeClock Clock { get; init; }
        public required DownloadService Service { get; init; }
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
        var clock = new FakeClock(new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc));

        return new Fixture
        {
            Database = database,
            Db = db,
            Clock = clock,
            Service = new DownloadService(db, clock),
            Ages = await BrowseTestData.LoadAgeGroupsAsync(db),
            CreatorId = creatorId
        };
    }

    private static DateTime Day(int day) => new(2026, 11, day, 0, 0, 0, DateTimeKind.Utc);

    private static string Key(string extension = "docx") => $"files/2026/12/{Guid.NewGuid():N}.{extension}";

    private static async Task<ContentFile> AddFileAsync(
        Fixture f, int contentId, string? key, FileKind kind = FileKind.Main, StorageType storage = StorageType.Local,
        bool downloadable = true, string name = "گزارش.docx")
    {
        var file = new ContentFile
        {
            ContentId = contentId,
            Kind = kind,
            StorageType = storage,
            StorageKey = key,
            ExternalUrl = storage == StorageType.External ? "https://example.org/a" : null,
            OriginalFileName = name,
            MimeType = "application/octet-stream",
            SizeBytes = 2048,
            IsDownloadable = downloadable
        };
        f.Db.ContentFiles.Add(file);
        await f.Db.SaveChangesAsync();
        return file;
    }

    [Fact]
    public async Task MainFile_ResolvesWithOriginalNameMimeTypeAndContentSlug()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "report", "گزارش", ContentFormat.Document, Day(1));
        var file = await AddFileAsync(f, content.Id, Key("pdf"), name: "گزارش سالانه.pdf");

        var resolved = await f.Service.ResolveAsync(file.Id, f.Adult);

        Assert.NotNull(resolved);
        Assert.Equal(file.Id, resolved.FileId);
        Assert.Equal(content.Id, resolved.ContentId);
        Assert.Equal("report", resolved.ContentSlug);
        Assert.Equal(file.StorageKey, resolved.StorageKey);
        Assert.Equal("گزارش سالانه.pdf", resolved.FileName);
        Assert.Equal("application/pdf", resolved.MimeType);
    }

    [Fact]
    public async Task AttachmentAndOfficeFiles_AreDownloadable()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "deck", "ارائه", ContentFormat.Presentation, Day(1));
        var attachment = await AddFileAsync(f, content.Id, Key("zip"), FileKind.Attachment);
        var pptx = await AddFileAsync(f, content.Id, Key("pptx"));

        Assert.NotNull(await f.Service.ResolveAsync(attachment.Id, f.Adult));
        Assert.NotNull(await f.Service.ResolveAsync(pptx.Id, f.Adult));
    }

    [Fact]
    public async Task PreviewExternalFlagOffBadKeyAndUnknownFiles_AreNotDownloadable()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "x", "متفرقه", ContentFormat.Document, Day(1));

        var preview = await AddFileAsync(f, content.Id, Key("pdf"), FileKind.Preview);
        var external = await AddFileAsync(f, content.Id, null, storage: StorageType.External);
        var flagOff = await AddFileAsync(f, content.Id, Key(), downloadable: false);
        var noKey = await AddFileAsync(f, content.Id, null);
        var traversal = await AddFileAsync(f, content.Id, "../secret.docx");

        Assert.Null(await f.Service.ResolveAsync(preview.Id, f.Adult));
        Assert.Null(await f.Service.ResolveAsync(external.Id, f.Adult));
        Assert.Null(await f.Service.ResolveAsync(flagOff.Id, f.Adult));
        Assert.Null(await f.Service.ResolveAsync(noKey.Id, f.Adult));
        Assert.Null(await f.Service.ResolveAsync(traversal.Id, f.Adult));
        Assert.Null(await f.Service.ResolveAsync(9999, f.Adult));
    }

    [Fact]
    public async Task FilesOfDraftArchivedOrChildHiddenContent_AreNotDownloadable()
    {
        await using var f = await CreateAsync();
        var draft = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "draft", "پیش‌نویس", ContentFormat.Document, Day(1), ContentStatus.Draft);
        var archived = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "arch", "بایگانی", ContentFormat.Document, Day(1), ContentStatus.Archived);
        var teen = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "teen", "نوجوان", ContentFormat.Document, Day(1), ageGroupIds: [f.Ages["teen"].Id]);

        var draftFile = await AddFileAsync(f, draft.Id, Key());
        var archivedFile = await AddFileAsync(f, archived.Id, Key());
        var teenFile = await AddFileAsync(f, teen.Id, Key());

        Assert.Null(await f.Service.ResolveAsync(draftFile.Id, f.Adult));
        Assert.Null(await f.Service.ResolveAsync(archivedFile.Id, f.Adult));
        Assert.Null(await f.Service.ResolveAsync(teenFile.Id, f.Child));
        Assert.NotNull(await f.Service.ResolveAsync(teenFile.Id, f.Adult));
    }

    [Fact]
    public async Task EachRecordedDownload_CreatesExactlyOneEventAndIncrementsTheCounter()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "report", "گزارش", ContentFormat.Document, Day(1));
        var file = await AddFileAsync(f, content.Id, Key("pdf"));
        var resolved = (await f.Service.ResolveAsync(file.Id, f.Adult))!;
        var teen = f.Ages["teen"];

        await f.Service.RecordAsync(f.CreatorId, resolved, teen.Id);

        var saved = await f.Db.DownloadEvents.AsNoTracking().SingleAsync();
        Assert.Equal(DownloadKind.File, saved.Kind);
        Assert.Equal(content.Id, saved.ContentId);
        Assert.Equal(file.Id, saved.FileId);
        Assert.Equal(f.CreatorId, saved.UserId);
        Assert.Equal(teen.Id, saved.AgeGroupId);
        Assert.Equal(f.Clock.UtcNow, saved.OccurredAt);
        Assert.Equal(1, await f.Db.ContentItems.AsNoTracking().Where(c => c.Id == content.Id).Select(c => c.DownloadCount).SingleAsync());

        await f.Service.RecordAsync(f.CreatorId, resolved, null);

        Assert.Equal(2, await f.Db.DownloadEvents.CountAsync());
        Assert.Equal(2, await f.Db.ContentItems.AsNoTracking().Where(c => c.Id == content.Id).Select(c => c.DownloadCount).SingleAsync());
    }
}
