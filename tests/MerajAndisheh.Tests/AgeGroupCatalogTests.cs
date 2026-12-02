using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.AgeGroups;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Taxonomy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۱: فهرست رده‌های سنی فعال (حافظه‌ی کوتاه‌مدت + باطل‌شدن با ویرایش پنل).</summary>
public class AgeGroupCatalogTests
{
    private static readonly DateTime Start = new(2026, 12, 2, 8, 0, 0, DateTimeKind.Utc);

    private static ServiceProvider BuildProvider(SqliteTestDatabase database)
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => database.CreateContext());
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task ReturnsOnlyActiveGroups_InSortOrder()
    {
        using var database = new SqliteTestDatabase();
        await using (var db = database.CreateContext())
        {
            await TaxonomyTestData.SeedAgeGroupsAsync(db);
            var teen = await db.AgeGroups.SingleAsync(a => a.Key == "teen");
            teen.IsActive = false;
            await db.SaveChangesAsync();
        }

        using var provider = BuildProvider(database);
        var catalog = new AgeGroupCatalog(provider.GetRequiredService<IServiceScopeFactory>(), new FakeClock(Start));

        var groups = await catalog.GetActiveAsync();

        Assert.Equal(new[] { "child", "youth", "adult" }, groups.Select(g => g.Key).ToArray());
    }

    [Fact]
    public async Task AdminEdit_IsVisibleImmediately_BecauseTheCatalogIsInvalidated()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);

        using var provider = BuildProvider(database);
        var catalog = new AgeGroupCatalog(provider.GetRequiredService<IServiceScopeFactory>(), new FakeClock(Start));
        var service = new AgeGroupAdminService(db, NullLogger<AgeGroupAdminService>.Instance, catalog);

        Assert.Equal(7, (await catalog.GetActiveAsync()).Single(g => g.Key == "child").MinAge);

        var child = (await service.ListAsync()).Single(a => a.Key == "child");
        var result = await service.SaveAsync(
            new AgeGroupSaveRequest(child.Id, child.Name, 6, child.MaxAge, child.ThemeKey, child.SortOrder, child.IsActive), 1);

        Assert.True(result.Succeeded);
        Assert.Equal(6, (await catalog.GetActiveAsync()).Single(g => g.Key == "child").MinAge);
    }

    [Fact]
    public async Task WithoutInvalidation_ChangesAppearAfterFiveMinutes()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);

        var clock = new FakeClock(Start);
        using var provider = BuildProvider(database);
        var catalog = new AgeGroupCatalog(provider.GetRequiredService<IServiceScopeFactory>(), clock);

        Assert.Equal(4, (await catalog.GetActiveAsync()).Count);

        // تغییر مستقیم در دیتابیس (بدون Invalidate): تا پایان مهلت، نتیجه‌ی قبلی می‌ماند
        var youth = await db.AgeGroups.SingleAsync(a => a.Key == "youth");
        youth.IsActive = false;
        await db.SaveChangesAsync();

        clock.Advance(TimeSpan.FromMinutes(4));
        Assert.Equal(4, (await catalog.GetActiveAsync()).Count);

        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.Equal(3, (await catalog.GetActiveAsync()).Count);
    }

    [Fact]
    public async Task Invalidate_ForcesAFreshRead()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);

        using var provider = BuildProvider(database);
        var catalog = new AgeGroupCatalog(provider.GetRequiredService<IServiceScopeFactory>(), new FakeClock(Start));
        Assert.Equal(4, (await catalog.GetActiveAsync()).Count);

        var adult = await db.AgeGroups.SingleAsync(a => a.Key == "adult");
        adult.IsActive = false;
        await db.SaveChangesAsync();

        catalog.Invalidate();

        Assert.DoesNotContain(await catalog.GetActiveAsync(), g => g.Key == "adult");
    }
}
