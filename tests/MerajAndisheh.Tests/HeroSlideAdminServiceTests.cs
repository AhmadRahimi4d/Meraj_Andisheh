using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Home;
using MerajAndisheh.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۸: مدیریت اسلایدر؛ تصویر از FileUploadService مرحله‌ی ۷ در محل عمومی ذخیره می‌شود.</summary>
public sealed class HeroSlideAdminServiceTests : IDisposable
{
    private const int Actor = 1;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "meraj-slides-tests-" + Guid.NewGuid().ToString("N"));
    private readonly FakeClock _clock = new(new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc));

    private HeroSlideAdminService CreateService(AppDbContext db, int maxOtherMb = 100)
    {
        var storage = new LocalFileStorage(Options.Create(new FileStorageOptions { RootPath = _root }), _clock);
        var uploads = new FileUploadService(storage, new FakeUploadLimitsProvider(new UploadLimits(500, maxOtherMb)));
        return new HeroSlideAdminService(db, uploads, storage, NullLogger<HeroSlideAdminService>.Instance);
    }

    private int FilesOnDisk()
        => Directory.Exists(_root) ? Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Count() : 0;

    private static byte[] Png(int length = 32)
    {
        var bytes = new byte[length];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(bytes, 0);
        return bytes;
    }

    private static byte[] Exe() => [0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0, 0xFF, 0xFF, 0, 0, 0xB8];

    private static string KeyFromUrl(string url) => "public/" + url["/media/".Length..];

    private static HeroSlideSaveRequest Request(
        int? id, string? title, byte[]? image = null, string? fileName = "slide.png", string? subtitle = null,
        string? link = null, int[]? ageGroupIds = null, bool active = true)
        => new(id, title, subtitle, link, ageGroupIds, active, image is null ? null : new MemoryStream(image), image is null ? null : fileName);

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task Create_StoresTheImagePublicly_AndAppendsToTheEnd()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var first = await service.SaveAsync(Request(null, "  اولی  ", Png(), subtitle: " زیرعنوان "), Actor);
        var second = await service.SaveAsync(Request(null, "دومی", Png()), Actor);

        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);

        var rows = await service.ListAsync();
        Assert.Equal(new[] { "اولی", "دومی" }, rows.Select(r => r.Title).ToArray());
        Assert.Equal("زیرعنوان", rows[0].Subtitle);
        Assert.Equal(new[] { 1, 2 }, rows.Select(r => r.SortOrder).ToArray());
        Assert.All(rows, r => Assert.StartsWith("/media/", r.ImageUrl));
        Assert.Equal(2, FilesOnDisk());
    }

    [Fact]
    public async Task Create_RequiresAnImage_AndSavesNothingWithout()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var result = await service.SaveAsync(Request(null, "بدون تصویر"), Actor);

        Assert.Equal(HomeError.ImageRequired, result.Error);
        Assert.Empty(await db.HeroSlides.ToListAsync());
    }

    [Fact]
    public async Task AnInvalidImage_IsRejected_WithTheUploadReason_AndNothingIsStored()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        // فایل اجرایی با پسوند png
        var result = await service.SaveAsync(Request(null, "بد", Exe(), "evil.png"), Actor);

        Assert.Equal(HomeError.ImageInvalid, result.Error);
        Assert.NotNull(result.UploadError);
        Assert.Empty(await db.HeroSlides.ToListAsync());
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task ValidationFailures_StoreNoFile()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        Assert.Equal(HomeError.TitleRequired, (await service.SaveAsync(Request(null, "   ", Png()), Actor)).Error);
        Assert.Equal(HomeError.TitleTooLong, (await service.SaveAsync(Request(null, new string('ا', 201), Png()), Actor)).Error);
        Assert.Equal(HomeError.SubtitleTooLong, (await service.SaveAsync(Request(null, "عنوان", Png(), subtitle: new string('ب', 301)), Actor)).Error);
        Assert.Equal(HomeError.LinkInvalid, (await service.SaveAsync(Request(null, "عنوان", Png(), link: "javascript:alert(1)"), Actor)).Error);
        Assert.Equal(HomeError.LinkInvalid, (await service.SaveAsync(Request(null, "عنوان", Png(), link: "//evil.example.com"), Actor)).Error);
        Assert.Equal(HomeError.LinkTooLong, (await service.SaveAsync(Request(null, "عنوان", Png(), link: "/" + new string('a', 500)), Actor)).Error);
        Assert.Equal(HomeError.AgeGroupNotFound, (await service.SaveAsync(Request(null, "عنوان", Png(), ageGroupIds: [999]), Actor)).Error);

        Assert.Empty(await db.HeroSlides.ToListAsync());
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task Edit_WithoutANewImage_KeepsTheOldOne()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = (await service.SaveAsync(Request(null, "قدیمی", Png()), Actor)).Id!.Value;
        var before = (await service.GetAsync(id))!.ImageUrl;

        var result = await service.SaveAsync(Request(id, "جدید", link: "/content", active: false), Actor);

        Assert.True(result.Succeeded);
        var row = (await service.GetAsync(id))!;
        Assert.Equal("جدید", row.Title);
        Assert.Equal("/content", row.LinkUrl);
        Assert.False(row.IsActive);
        Assert.Equal(before, row.ImageUrl);
        Assert.Equal(1, FilesOnDisk());
    }

    [Fact]
    public async Task Edit_WithANewImage_ReplacesAndDeletesTheOldFile()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = (await service.SaveAsync(Request(null, "اسلاید", Png()), Actor)).Id!.Value;
        var before = (await service.GetAsync(id))!.ImageUrl;

        await service.SaveAsync(Request(id, "اسلاید", Png(64)), Actor);

        var after = (await service.GetAsync(id))!.ImageUrl;
        Assert.NotEqual(before, after);
        Assert.Equal(1, FilesOnDisk());
        Assert.False(File.Exists(Path.Combine(_root, KeyFromUrl(before!).Replace('/', Path.DirectorySeparatorChar))));
    }

    [Fact]
    public async Task Edit_OfAnUnknownSlide_IsNotFound()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var result = await service.SaveAsync(Request(999, "عنوان", Png()), Actor);

        Assert.Equal(HomeError.NotFound, result.Error);
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task AgeGroups_CanBeSeveral_ChangedAndCleared()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var ages = await BrowseTestData.LoadAgeGroupsAsync(db);
        var service = CreateService(db);

        var id = (await service.SaveAsync(Request(null, "کودک و نوجوان", Png(), ageGroupIds: [ages["child"].Id, ages["teen"].Id]), Actor)).Id!.Value;
        var row = (await service.GetAsync(id))!;
        Assert.Equal(new[] { ages["child"].Id, ages["teen"].Id }.OrderBy(x => x).ToArray(), row.AgeGroupIds.ToArray());
        Assert.Equal(2, row.AgeGroupNames.Count);
        Assert.All(row.AgeGroupNames, name => Assert.False(string.IsNullOrWhiteSpace(name)));

        // تغییر: نوجوان برداشته، جوان افزوده، کودک می‌ماند (تکراری‌ها یک بار شمرده می‌شوند)
        await service.SaveAsync(Request(id, "کودک و جوان", ageGroupIds: [ages["child"].Id, ages["youth"].Id, ages["youth"].Id]), Actor);
        Assert.Equal(new[] { ages["child"].Id, ages["youth"].Id }.OrderBy(x => x).ToArray(), (await service.GetAsync(id))!.AgeGroupIds.ToArray());
        Assert.Equal(2, await db.HeroSlideAgeGroups.CountAsync());

        // هیچ‌کدام = برای همه
        await service.SaveAsync(Request(id, "همه", ageGroupIds: []), Actor);
        var cleared = (await service.GetAsync(id))!;
        Assert.Empty(cleared.AgeGroupIds);
        Assert.Empty(cleared.AgeGroupNames);
        Assert.Equal(0, await db.HeroSlideAgeGroups.CountAsync());
    }

    [Fact]
    public async Task AnUnknownAgeGroupAmongSeveral_RejectsTheWholeSave()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var ages = await BrowseTestData.LoadAgeGroupsAsync(db);
        var service = CreateService(db);

        var result = await service.SaveAsync(Request(null, "اسلاید", Png(), ageGroupIds: [ages["child"].Id, 999]), Actor);

        Assert.Equal(HomeError.AgeGroupNotFound, result.Error);
        Assert.Empty(await db.HeroSlides.ToListAsync());
        Assert.Equal(0, FilesOnDisk());
    }

    [Fact]
    public async Task DeletingASlide_RemovesItsAgeGroupRows()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var ages = await BrowseTestData.LoadAgeGroupsAsync(db);
        var service = CreateService(db);
        var id = (await service.SaveAsync(Request(null, "اسلاید", Png(), ageGroupIds: [ages["child"].Id, ages["teen"].Id]), Actor)).Id!.Value;

        await service.DeleteAsync(id, Actor);

        Assert.Equal(0, await db.HeroSlideAgeGroups.CountAsync());
    }

    [Fact]
    public async Task Move_SwapsNeighbours_AndIgnoresImpossibleMoves()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var a = (await service.SaveAsync(Request(null, "الف", Png()), Actor)).Id!.Value;
        var b = (await service.SaveAsync(Request(null, "ب", Png()), Actor)).Id!.Value;
        var c = (await service.SaveAsync(Request(null, "ج", Png()), Actor)).Id!.Value;

        await service.MoveAsync(c, -1);
        Assert.Equal(new[] { "الف", "ج", "ب" }, (await service.ListAsync()).Select(r => r.Title).ToArray());

        await service.MoveAsync(a, -1); // اولی بالاتر نمی‌رود؛ خطا هم نیست
        Assert.True((await service.MoveAsync(a, -1)).Succeeded);
        Assert.Equal(new[] { "الف", "ج", "ب" }, (await service.ListAsync()).Select(r => r.Title).ToArray());

        await service.MoveAsync(a, 1);
        Assert.Equal(new[] { "ج", "الف", "ب" }, (await service.ListAsync()).Select(r => r.Title).ToArray());
        Assert.Equal(new[] { 1, 2, 3 }, (await service.ListAsync()).Select(r => r.SortOrder).ToArray());

        Assert.Equal(HomeError.NotFound, (await service.MoveAsync(999, 1)).Error);
        Assert.NotEqual(0, b);
    }

    [Fact]
    public async Task SetActive_TogglesTheFlag()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = (await service.SaveAsync(Request(null, "اسلاید", Png()), Actor)).Id!.Value;

        await service.SetActiveAsync(id, false);
        Assert.False((await service.GetAsync(id))!.IsActive);

        await service.SetActiveAsync(id, true);
        Assert.True((await service.GetAsync(id))!.IsActive);

        Assert.Equal(HomeError.NotFound, (await service.SetActiveAsync(999, true)).Error);
    }

    [Fact]
    public async Task Delete_RemovesTheSlideAndItsImageFile()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = (await service.SaveAsync(Request(null, "اسلاید", Png()), Actor)).Id!.Value;
        Assert.Equal(1, FilesOnDisk());

        var result = await service.DeleteAsync(id, Actor);

        Assert.True(result.Succeeded);
        Assert.Empty(await db.HeroSlides.ToListAsync());
        Assert.Equal(0, FilesOnDisk());
        Assert.Equal(HomeError.NotFound, (await service.DeleteAsync(id, Actor)).Error);
    }
}
