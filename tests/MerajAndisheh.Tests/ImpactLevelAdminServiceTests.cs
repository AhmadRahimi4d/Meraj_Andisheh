using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Taxonomy;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مدیریت سطوح اثرگذاری (مرحله‌ی ۸).</summary>
public class ImpactLevelAdminServiceTests
{
    private const int Actor = 1;

    private static ImpactLevelAdminService CreateService(MerajAndisheh.Infrastructure.Data.AppDbContext db)
        => new(db, NullLogger<ImpactLevelAdminService>.Instance);

    [Fact]
    public async Task Levels_AreListedBySortOrder()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        await service.SaveAsync(new ImpactLevelSaveRequest(null, "زیاد", 3), Actor);
        await service.SaveAsync(new ImpactLevelSaveRequest(null, "کم", 1), Actor);
        await service.SaveAsync(new ImpactLevelSaveRequest(null, "متوسط", 2), Actor);

        var rows = await service.ListAsync();

        Assert.Equal(new[] { "کم", "متوسط", "زیاد" }, rows.Select(r => r.Name));
    }

    [Fact]
    public async Task Edit_ChangesNameAndOrder()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = (await service.SaveAsync(new ImpactLevelSaveRequest(null, "کم", 1), Actor)).Id!.Value;

        var result = await service.SaveAsync(new ImpactLevelSaveRequest(id, "خیلی کم", 7), Actor);

        Assert.True(result.Succeeded);
        var row = (await service.GetAsync(id))!;
        Assert.Equal("خیلی کم", row.Name);
        Assert.Equal(7, row.SortOrder);
    }

    [Fact]
    public async Task DuplicateAndInvalidInput_AreRejected()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        await service.SaveAsync(new ImpactLevelSaveRequest(null, "کم", 1), Actor);

        Assert.Equal(TaxonomyError.NameDuplicate, (await service.SaveAsync(new ImpactLevelSaveRequest(null, "کم", 2), Actor)).Error);
        Assert.Equal(TaxonomyError.NameRequired, (await service.SaveAsync(new ImpactLevelSaveRequest(null, " ", 2), Actor)).Error);
        Assert.Equal(TaxonomyError.NameTooLong, (await service.SaveAsync(new ImpactLevelSaveRequest(null, new string('ا', 41), 2), Actor)).Error);
        Assert.Equal(TaxonomyError.SortOrderInvalid, (await service.SaveAsync(new ImpactLevelSaveRequest(null, "جدید", 10000), Actor)).Error);
        Assert.Equal(TaxonomyError.NotFound, (await service.SaveAsync(new ImpactLevelSaveRequest(55, "x", 1), Actor)).Error);
    }

    [Fact]
    public async Task DeleteLevelUsedByContent_IsRejected_ButUnusedCanBeDeleted()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var used = (await service.SaveAsync(new ImpactLevelSaveRequest(null, "زیاد", 3), Actor)).Id!.Value;
        var free = (await service.SaveAsync(new ImpactLevelSaveRequest(null, "کم", 1), Actor)).Id!.Value;

        var creator = await TaxonomyTestData.AddCreatorAsync(db);
        await TaxonomyTestData.AddContentAsync(db, creator, "with-impact", used);

        Assert.Equal(TaxonomyError.InUse, (await service.DeleteAsync(used, Actor)).Error);
        Assert.True((await service.DeleteAsync(free, Actor)).Succeeded);
        Assert.Equal(1, (await service.GetAsync(used))!.ContentCount);
    }
}
