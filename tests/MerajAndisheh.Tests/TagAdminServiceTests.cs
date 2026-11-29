using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Taxonomy;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مدیریت برچسب‌ها از پنل (مرحله‌ی ۸).</summary>
public class TagAdminServiceTests
{
    private const int Actor = 1;

    private static TagAdminService CreateService(MerajAndisheh.Infrastructure.Data.AppDbContext db)
        => new(db, NullLogger<TagAdminService>.Instance);

    [Fact]
    public async Task CreateAndEdit_Work_AndSlugStaysStable()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var created = await service.SaveAsync(new TagSaveRequest(null, "  سواد   رسانه‌ای "), Actor);
        Assert.True(created.Succeeded);

        var row = (await service.GetAsync(created.Id!.Value))!;
        Assert.Equal("سواد رسانه‌ای", row.Name);
        var slug = row.Slug;

        await service.SaveAsync(new TagSaveRequest(created.Id, "تبلیغات"), Actor);

        var edited = (await service.GetAsync(created.Id.Value))!;
        Assert.Equal("تبلیغات", edited.Name);
        Assert.Equal(slug, edited.Slug);
    }

    [Fact]
    public async Task DuplicateNames_AreRejected_IncludingArabicLettersAndHalfSpaces()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        await service.SaveAsync(new TagSaveRequest(null, "کتاب"), Actor);
        await service.SaveAsync(new TagSaveRequest(null, "می‌شود"), Actor);

        var arabic = await service.SaveAsync(new TagSaveRequest(null, "كتاب"), Actor);
        var spaced = await service.SaveAsync(new TagSaveRequest(null, "می شود"), Actor);

        Assert.Equal(TaxonomyError.NameDuplicate, arabic.Error);
        Assert.Equal(TaxonomyError.NameDuplicate, spaced.Error);
    }

    [Fact]
    public async Task InvalidNames_AreRejected()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var empty = await service.SaveAsync(new TagSaveRequest(null, "  "), Actor);
        var tooLong = await service.SaveAsync(new TagSaveRequest(null, new string('ا', 61)), Actor);
        var missing = await service.SaveAsync(new TagSaveRequest(77, "x"), Actor);

        Assert.Equal(TaxonomyError.NameRequired, empty.Error);
        Assert.Equal(TaxonomyError.NameTooLong, tooLong.Error);
        Assert.Equal(60, tooLong.Argument);
        Assert.Equal(TaxonomyError.NotFound, missing.Error);
    }

    [Fact]
    public async Task Search_FiltersByName_PagesAndCountsUsage()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        for (var i = 1; i <= 5; i++) await service.SaveAsync(new TagSaveRequest(null, $"برچسب {i}"), Actor);
        await service.SaveAsync(new TagSaveRequest(null, "تبلیغات"), Actor);

        var creator = await TaxonomyTestData.AddCreatorAsync(db);
        var content = await TaxonomyTestData.AddContentAsync(db, creator);
        var used = (await service.SearchAsync("تبلیغات", 1, 10)).Items.Single();
        db.ContentTags.Add(new ContentTag { ContentId = content.Id, TagId = used.Id });
        await db.SaveChangesAsync();

        var all = await service.SearchAsync(null, 1, 4);
        var secondPage = await service.SearchAsync(null, 2, 4);
        var filtered = await service.SearchAsync("برچسب", 1, 10);
        var usage = await service.SearchAsync("تبلیغات", 1, 10);

        Assert.Equal(6, all.TotalCount);
        Assert.Equal(4, all.Items.Count);
        Assert.Equal(2, secondPage.Items.Count);
        Assert.Equal(5, filtered.TotalCount);
        Assert.Equal(1, usage.Items.Single().ContentCount);
    }

    [Fact]
    public async Task DeleteTagInUse_IsRejected_ButUnusedTagCanBeDeleted()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var used = (await service.SaveAsync(new TagSaveRequest(null, "استفاده‌شده"), Actor)).Id!.Value;
        var free = (await service.SaveAsync(new TagSaveRequest(null, "آزاد"), Actor)).Id!.Value;

        var creator = await TaxonomyTestData.AddCreatorAsync(db);
        var content = await TaxonomyTestData.AddContentAsync(db, creator);
        db.ContentTags.Add(new ContentTag { ContentId = content.Id, TagId = used });
        await db.SaveChangesAsync();

        Assert.Equal(TaxonomyError.InUse, (await service.DeleteAsync(used, Actor)).Error);
        Assert.True((await service.DeleteAsync(free, Actor)).Succeeded);
        Assert.Null(await service.GetAsync(free));
        Assert.Equal(TaxonomyError.NotFound, (await service.DeleteAsync(free, Actor)).Error);
    }
}
