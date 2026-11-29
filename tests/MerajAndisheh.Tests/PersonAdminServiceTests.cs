using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Storage;
using MerajAndisheh.Infrastructure.Taxonomy;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مدیریت شخصیت‌ها و عکسشان (مرحله‌ی ۸؛ عکس از FileUploadService مرحله‌ی ۷ در محل عمومی ذخیره می‌شود).</summary>
public sealed class PersonAdminServiceTests : IDisposable
{
    private const int Actor = 1;
    private const long Mb = 1024L * 1024L;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "meraj-people-tests-" + Guid.NewGuid().ToString("N"));
    private readonly FakeClock _clock = new(new DateTime(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc));

    private LocalFileStorage Storage() => new(Options.Create(new FileStorageOptions { RootPath = _root }), _clock);

    private PersonAdminService CreateService(AppDbContext db, int maxOtherMb = 100)
    {
        var storage = Storage();
        var uploads = new FileUploadService(storage, new FakeUploadLimitsProvider(new UploadLimits(500, maxOtherMb)));
        return new PersonAdminService(db, uploads, storage, NullLogger<PersonAdminService>.Instance);
    }

    private int FilesOnDisk()
        => Directory.Exists(_root) ? Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Count() : 0;

    private static byte[] Png(int length = 32)
    {
        var bytes = new byte[length];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(bytes, 0);
        return bytes;
    }

    private static byte[] Pdf() => System.Text.Encoding.ASCII.GetBytes("%PDF-1.7\n.........");

    private static byte[] Exe() => [0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0, 0xFF, 0xFF, 0, 0, 0xB8];

    private static string KeyFromUrl(string url) => "public/" + url["/media/".Length..];

    private static PersonSaveRequest Request(int? id, string? name, string? bio = null, byte[]? photo = null, string? fileName = null, bool removePhoto = false)
        => new(id, name, bio, photo is null ? null : new MemoryStream(photo), fileName, removePhoto);

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task CreateWithoutPhoto_TrimsNameAndStoresBio()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var result = await service.SaveAsync(Request(null, "  شهید   سلیمانی ", "  توضیح کوتاه  "), Actor);

        Assert.True(result.Succeeded);
        var row = (await service.GetAsync(result.Id!.Value))!;
        Assert.Equal("شهید سلیمانی", row.Name);
        Assert.Equal("توضیح کوتاه", row.Bio);
        Assert.Null(row.PhotoUrl);
        Assert.Equal("شهید-سلیمانی", row.Slug);
    }

    [Fact]
    public async Task CreateWithPhoto_StoresItPubliclyAndShowsItsUrl()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var result = await service.SaveAsync(Request(null, "علی", photo: Png(), fileName: "ali.PNG"), Actor);

        Assert.True(result.Succeeded);
        var row = (await service.GetAsync(result.Id!.Value))!;
        Assert.NotNull(row.PhotoUrl);
        Assert.StartsWith("/media/", row.PhotoUrl);
        Assert.True(await Storage().ExistsAsync(KeyFromUrl(row.PhotoUrl!)));
        Assert.Equal(1, FilesOnDisk());
    }

    [Fact]
    public async Task ReplacingThePhoto_DeletesTheOldFile()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = (await service.SaveAsync(Request(null, "علی", photo: Png(), fileName: "a.png"), Actor)).Id!.Value;
        var oldKey = KeyFromUrl((await service.GetAsync(id))!.PhotoUrl!);

        var result = await service.SaveAsync(Request(id, "علی", photo: Png(64), fileName: "b.png"), Actor);

        Assert.True(result.Succeeded);
        var newKey = KeyFromUrl((await service.GetAsync(id))!.PhotoUrl!);
        Assert.NotEqual(oldKey, newKey);
        Assert.False(await Storage().ExistsAsync(oldKey));
        Assert.True(await Storage().ExistsAsync(newKey));
        Assert.Equal(1, FilesOnDisk());
    }

    [Fact]
    public async Task EditingWithoutANewPhoto_KeepsTheCurrentOne()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = (await service.SaveAsync(Request(null, "علی", photo: Png(), fileName: "a.png"), Actor)).Id!.Value;
        var before = (await service.GetAsync(id))!.PhotoUrl;

        await service.SaveAsync(Request(id, "علی رضا", "بیو"), Actor);

        var after = (await service.GetAsync(id))!;
        Assert.Equal(before, after.PhotoUrl);
        Assert.Equal("علی رضا", after.Name);
        Assert.Equal(1, FilesOnDisk());
    }

    [Fact]
    public async Task RemovePhoto_DeletesTheFileAndClearsTheUrl()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = (await service.SaveAsync(Request(null, "علی", photo: Png(), fileName: "a.png"), Actor)).Id!.Value;

        var result = await service.SaveAsync(Request(id, "علی", removePhoto: true), Actor);

        Assert.True(result.Succeeded);
        Assert.Null((await service.GetAsync(id))!.PhotoUrl);
        Assert.Equal(0, FilesOnDisk());
    }

    [Theory]
    [InlineData("exe-renamed")]
    [InlineData("pdf")]
    [InlineData("forbidden")]
    public async Task InvalidPhoto_IsRejected_AndNothingIsSaved(string kind)
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var (bytes, name, expected) = kind switch
        {
            "exe-renamed" => (Exe(), "photo.png", UploadError.SignatureMismatch),
            "pdf" => (Pdf(), "photo.pdf", UploadError.PublicRequiresImage),
            _ => (Exe(), "photo.exe", UploadError.ExtensionForbidden)
        };

        var result = await service.SaveAsync(Request(null, "علی", photo: bytes, fileName: name), Actor);

        Assert.False(result.Succeeded);
        Assert.Equal(TaxonomyError.PhotoInvalid, result.Error);
        Assert.Equal(expected, result.UploadError);
        Assert.Empty((await service.SearchAsync(null, 1, 10)).Items);
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task TooLargePhoto_IsRejected_WithTheLimit()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db, maxOtherMb: 1);

        var result = await service.SaveAsync(Request(null, "علی", photo: Png((int)(2 * Mb)), fileName: "big.png"), Actor);

        Assert.Equal(TaxonomyError.PhotoInvalid, result.Error);
        Assert.Equal(UploadError.TooLarge, result.UploadError);
        Assert.Equal(1, result.Argument);
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task NameProblems_AreReportedBeforeAnyFileIsStored()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var empty = await service.SaveAsync(Request(null, "  ", photo: Png(), fileName: "a.png"), Actor);
        var tooLong = await service.SaveAsync(Request(null, new string('ا', 101), photo: Png(), fileName: "a.png"), Actor);
        var bioTooLong = await service.SaveAsync(Request(null, "علی", new string('ب', 1001), Png(), "a.png"), Actor);
        var missing = await service.SaveAsync(Request(404, "علی", photo: Png(), fileName: "a.png"), Actor);

        Assert.Equal(TaxonomyError.NameRequired, empty.Error);
        Assert.Equal(TaxonomyError.NameTooLong, tooLong.Error);
        Assert.Equal(TaxonomyError.BioTooLong, bioTooLong.Error);
        Assert.Equal(1000, bioTooLong.Argument);
        Assert.Equal(TaxonomyError.NotFound, missing.Error);
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task SameNamedPeople_AreAllowed_WithDifferentSlugs()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var first = (await service.SaveAsync(Request(null, "محمد احمدی"), Actor)).Id!.Value;
        var second = (await service.SaveAsync(Request(null, "محمد احمدی"), Actor)).Id!.Value;

        Assert.Equal("محمد-احمدی", (await service.GetAsync(first))!.Slug);
        Assert.Equal("محمد-احمدی-2", (await service.GetAsync(second))!.Slug);
    }

    [Fact]
    public async Task Search_FiltersAndPages()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        for (var i = 1; i <= 5; i++) await service.SaveAsync(Request(null, $"شخص {i}"), Actor);
        await service.SaveAsync(Request(null, "استاد"), Actor);

        var firstPage = await service.SearchAsync(null, 1, 4);
        var filtered = await service.SearchAsync("شخص", 1, 10);

        Assert.Equal(6, firstPage.TotalCount);
        Assert.Equal(4, firstPage.Items.Count);
        Assert.Equal(2, firstPage.TotalPages);
        Assert.Equal(5, filtered.TotalCount);
    }

    [Fact]
    public async Task DeletePersonInUse_IsRejected_AndKeepsThePhoto()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = (await service.SaveAsync(Request(null, "علی", photo: Png(), fileName: "a.png"), Actor)).Id!.Value;

        var creator = await TaxonomyTestData.AddCreatorAsync(db);
        var content = await TaxonomyTestData.AddContentAsync(db, creator);
        db.ContentPeople.Add(new ContentPerson { ContentId = content.Id, PersonId = id });
        await db.SaveChangesAsync();

        var result = await service.DeleteAsync(id, Actor);

        Assert.Equal(TaxonomyError.InUse, result.Error);
        Assert.Equal(1, FilesOnDisk());
        Assert.Equal(1, (await service.GetAsync(id))!.ContentCount);
    }

    [Fact]
    public async Task DeleteUnusedPerson_RemovesThePhotoFileToo()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = (await service.SaveAsync(Request(null, "علی", photo: Png(), fileName: "a.png"), Actor)).Id!.Value;

        var result = await service.DeleteAsync(id, Actor);

        Assert.True(result.Succeeded);
        Assert.Null(await service.GetAsync(id));
        Assert.Equal(0, FilesOnDisk());
        Assert.Equal(TaxonomyError.NotFound, (await service.DeleteAsync(id, Actor)).Error);
    }
}
