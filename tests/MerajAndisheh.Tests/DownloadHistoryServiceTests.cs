using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Downloads;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۵: تاریخچه‌ی دانلودها فقط برای خود کاربر.</summary>
public class DownloadHistoryServiceTests
{
    private static readonly DateTime T0 = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required DownloadHistoryService Service { get; init; }
        public required Dictionary<string, AgeGroupOption> Ages { get; init; }
        public required int UserA { get; init; }
        public required int UserB { get; init; }

        public async Task<(ContentItem Content, ContentFile File)> AddContentWithFileAsync(string slug, string fileName, ContentStatus status = ContentStatus.Published, int[]? ageGroupIds = null)
        {
            var content = await BrowseTestData.AddContentAsync(Db, UserA, slug, "عنوان " + slug, ContentFormat.Document, T0, status, ageGroupIds: ageGroupIds);
            var file = new ContentFile
            {
                ContentId = content.Id,
                Kind = FileKind.Main,
                StorageType = StorageType.Local,
                StorageKey = $"files/2026/12/{Guid.NewGuid():N}.docx",
                OriginalFileName = fileName,
                MimeType = "application/octet-stream",
                IsDownloadable = true
            };
            Db.ContentFiles.Add(file);
            await Db.SaveChangesAsync();
            return (content, file);
        }

        public async Task DownloadAsync(int userId, ContentItem content, ContentFile? file, int minutes, DownloadKind kind = DownloadKind.File)
        {
            Db.DownloadEvents.Add(new DownloadEvent
            {
                Kind = kind, ContentId = content.Id, FileId = file?.Id, UserId = userId, OccurredAt = T0.AddMinutes(minutes)
            });
            await Db.SaveChangesAsync();
        }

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
        var userA = await TaxonomyTestData.AddCreatorAsync(db);
        var userB = await ContentReactionServiceTests.AddUserAsync(db, "member-b");

        return new Fixture
        {
            Database = database,
            Db = db,
            Service = new DownloadHistoryService(db),
            Ages = await BrowseTestData.LoadAgeGroupsAsync(db),
            UserA = userA,
            UserB = userB
        };
    }

    [Fact]
    public async Task History_IsNewestFirst_OwnOnly_AndFileEventsOnly()
    {
        await using var f = await CreateAsync();
        var (c1, f1) = await f.AddContentWithFileAsync("one", "اول.docx");
        var (c2, f2) = await f.AddContentWithFileAsync("two", "دوم.docx");

        await f.DownloadAsync(f.UserA, c1, f1, 1);
        await f.DownloadAsync(f.UserA, c2, f2, 5);
        await f.DownloadAsync(f.UserB, c1, f1, 9);                         // کاربر دیگر
        await f.DownloadAsync(f.UserA, c1, null, 12, DownloadKind.Story);  // استوری، دانلود فایل نیست

        var rows = await f.Service.GetAsync(f.UserA, f.Ages["adult"], 10);

        Assert.Equal(["دوم.docx", "اول.docx"], rows.Select(r => r.FileName ?? string.Empty).ToArray());
        Assert.Equal(["two", "one"], rows.Select(r => r.ContentSlug ?? string.Empty).ToArray());
        Assert.Equal(["عنوان two", "عنوان one"], rows.Select(r => r.ContentTitle).ToArray());
        Assert.Equal(T0.AddMinutes(5), rows[0].OccurredAt);

        Assert.Single(await f.Service.GetAsync(f.UserA, f.Ages["adult"], 1));
        Assert.Empty(await f.Service.GetAsync(f.UserA, f.Ages["adult"], 0));
    }

    [Fact]
    public async Task ContentLink_IsOnlyGivenWhileTheContentIsViewable()
    {
        await using var f = await CreateAsync();
        var (published, pf) = await f.AddContentWithFileAsync("pub", "a.docx");
        var (archived, af) = await f.AddContentWithFileAsync("arch", "b.docx");
        var (teen, tf) = await f.AddContentWithFileAsync("teen", "c.docx", ageGroupIds: [f.Ages["teen"].Id]);
        await f.DownloadAsync(f.UserA, published, pf, 1);
        await f.DownloadAsync(f.UserA, archived, af, 2);
        await f.DownloadAsync(f.UserA, teen, tf, 3);
        await f.Db.ContentItems.Where(c => c.Id == archived.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ContentStatus.Archived));

        var adult = (await f.Service.GetAsync(f.UserA, f.Ages["adult"], 10)).ToDictionary(r => r.FileName!, r => r.ContentSlug);
        Assert.Equal("pub", adult["a.docx"]);
        Assert.Null(adult["b.docx"]);   // بایگانی‌شده: عنوان می‌ماند، لینک نه
        Assert.Equal("teen", adult["c.docx"]);

        var child = (await f.Service.GetAsync(f.UserA, f.Ages["child"], 10)).ToDictionary(r => r.FileName!, r => r.ContentSlug);
        Assert.Null(child["c.docx"]);
    }

    [Fact]
    public async Task DeletedFile_KeepsTheRowWithoutAFileName()
    {
        await using var f = await CreateAsync();
        var (content, file) = await f.AddContentWithFileAsync("one", "اول.docx");
        await f.DownloadAsync(f.UserA, content, file, 1);

        await f.Db.ContentFiles.Where(x => x.Id == file.Id).ExecuteDeleteAsync();

        var row = Assert.Single(await f.Service.GetAsync(f.UserA, f.Ages["adult"], 10));
        Assert.Null(row.FileName);
        Assert.Equal("one", row.ContentSlug);
    }
}
