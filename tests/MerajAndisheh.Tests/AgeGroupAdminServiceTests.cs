using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Taxonomy;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>ویرایش رده‌های سنی از پنل (مرحله‌ی ۸).</summary>
public class AgeGroupAdminServiceTests
{
    private const int Actor = 1;

    private static AgeGroupAdminService CreateService(MerajAndisheh.Infrastructure.Data.AppDbContext db)
        => new(db, NullLogger<AgeGroupAdminService>.Instance);

    private static AgeGroupSaveRequest From(AgeGroupRow row, string? name = null, int? min = null, int? max = -1, string? theme = null, int? sort = null, bool? active = null)
        => new(row.Id,
            name ?? row.Name,
            min ?? row.MinAge,
            max == -1 ? row.MaxAge : max,
            theme ?? row.ThemeKey,
            sort ?? row.SortOrder,
            active ?? row.IsActive);

    [Fact]
    public async Task ChangingChildRangeFrom7_11To6_11_IsAppliedImmediately()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var service = CreateService(db);
        var child = (await service.ListAsync()).Single(a => a.Key == "child");
        Assert.Equal(7, child.MinAge);

        var result = await service.SaveAsync(From(child, min: 6), Actor);

        Assert.True(result.Succeeded);

        // یک اتصال تازه (مثل درخواست بعدیِ سایت) همان لحظه مقدار جدید را می‌بیند
        await using var fresh = database.CreateContext();
        var reloaded = (await CreateService(fresh).ListAsync()).Single(a => a.Key == "child");
        Assert.Equal(6, reloaded.MinAge);
        Assert.Equal(11, reloaded.MaxAge);
    }

    [Fact]
    public async Task OverlappingRange_IsRejected_AndNothingChanges()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var service = CreateService(db);
        var child = (await service.ListAsync()).Single(a => a.Key == "child");

        var result = await service.SaveAsync(From(child, max: 12), Actor);

        Assert.Equal(TaxonomyError.AgeOverlap, result.Error);
        Assert.Equal(11, (await service.GetAsync(child.Id))!.MaxAge);
    }

    [Fact]
    public async Task EditNameThemeAndOrder_Work()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var service = CreateService(db);
        var adult = (await service.ListAsync()).Single(a => a.Key == "adult");

        var result = await service.SaveAsync(From(adult, name: "  والدین و مربیان ", theme: ThemeCatalog.Modern, sort: 9), Actor);

        Assert.True(result.Succeeded);
        var row = (await service.GetAsync(adult.Id))!;
        Assert.Equal("والدین و مربیان", row.Name);
        Assert.Equal(ThemeCatalog.Modern, row.ThemeKey);
        Assert.Equal(9, row.SortOrder);
        Assert.Equal("adult", row.Key); // کلید ثابت است
    }

    [Fact]
    public async Task InvalidInput_IsRejected()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var service = CreateService(db);
        var teen = (await service.ListAsync()).Single(a => a.Key == "teen");

        Assert.Equal(TaxonomyError.NameRequired, (await service.SaveAsync(From(teen, name: " "), Actor)).Error);
        Assert.Equal(TaxonomyError.NameTooLong, (await service.SaveAsync(From(teen, name: new string('ا', 61)), Actor)).Error);
        Assert.Equal(TaxonomyError.ThemeInvalid, (await service.SaveAsync(From(teen, theme: "neon"), Actor)).Error);
        Assert.Equal(TaxonomyError.SortOrderInvalid, (await service.SaveAsync(From(teen, sort: -5), Actor)).Error);
        Assert.Equal(TaxonomyError.AgeMinInvalid, (await service.SaveAsync(From(teen, min: 0), Actor)).Error);
        Assert.Equal(TaxonomyError.AgeMaxInvalid, (await service.SaveAsync(From(teen, min: 12, max: 10), Actor)).Error);
        Assert.Equal(TaxonomyError.NotFound, (await service.SaveAsync(new AgeGroupSaveRequest(999, "x", 1, 2, ThemeCatalog.Modern, 1, true), Actor)).Error);
    }

    [Fact]
    public async Task LastActiveGroup_CannotBeDeactivated_ButOthersCan()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var service = CreateService(db);
        var groups = await service.ListAsync();

        foreach (var group in groups.Where(g => g.Key != "adult"))
        {
            Assert.True((await service.SaveAsync(From(group, active: false), Actor)).Succeeded);
        }

        var adult = (await service.ListAsync()).Single(a => a.Key == "adult");
        var result = await service.SaveAsync(From(adult, active: false), Actor);

        Assert.Equal(TaxonomyError.LastActiveAgeGroup, result.Error);
        Assert.True((await service.GetAsync(adult.Id))!.IsActive);
    }
}
