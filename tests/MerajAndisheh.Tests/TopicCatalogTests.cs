using MerajAndisheh.Infrastructure.Taxonomy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۲: درخت موضوعات فعال (حافظه‌ی کوتاه‌مدت + باطل‌شدن با ویرایش پنل).</summary>
public class TopicCatalogTests
{
    private static readonly DateTime Start = new(2026, 12, 2, 8, 0, 0, DateTimeKind.Utc);

    private static ServiceProvider BuildProvider(SqliteTestDatabase database)
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => database.CreateContext());
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task InactiveTopic_AndItsChildren_AreNotInTheTree()
    {
        using var database = new SqliteTestDatabase();
        await using (var db = database.CreateContext())
        {
            var history = await BrowseTestData.AddTopicAsync(db, "تاریخ");
            await BrowseTestData.AddTopicAsync(db, "ایران معاصر", history.Id);
            var hidden = await BrowseTestData.AddTopicAsync(db, "پنهان", sortOrder: 2, isActive: false);
            await BrowseTestData.AddTopicAsync(db, "زیرِ پنهان", hidden.Id);
        }

        using var provider = BuildProvider(database);
        var catalog = new TopicCatalog(provider.GetRequiredService<IServiceScopeFactory>(), new FakeClock(Start));

        var tree = await catalog.GetTreeAsync();

        Assert.Equal(new[] { "تاریخ", "ایران معاصر" }, tree.Entries.Select(e => e.Node.Name).ToArray());
    }

    [Fact]
    public async Task AdminDeactivation_IsVisibleImmediately_BecauseTheCatalogIsInvalidated()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var history = await BrowseTestData.AddTopicAsync(db, "تاریخ");
        await BrowseTestData.AddTopicAsync(db, "رسانه", sortOrder: 2);

        using var provider = BuildProvider(database);
        var catalog = new TopicCatalog(provider.GetRequiredService<IServiceScopeFactory>(), new FakeClock(Start));
        var service = new TopicAdminService(db, NullLogger<TopicAdminService>.Instance, catalog);

        Assert.Equal(2, (await catalog.GetTreeAsync()).Roots.Count);

        var result = await service.SetActiveAsync(history.Id, false, 1);

        Assert.True(result.Succeeded);
        Assert.Equal(new[] { "رسانه" }, (await catalog.GetTreeAsync()).Roots.Select(n => n.Name).ToArray());
    }

    [Fact]
    public async Task WithoutInvalidation_ChangesAppearAfterFiveMinutes()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var history = await BrowseTestData.AddTopicAsync(db, "تاریخ");

        var clock = new FakeClock(Start);
        using var provider = BuildProvider(database);
        var catalog = new TopicCatalog(provider.GetRequiredService<IServiceScopeFactory>(), clock);

        Assert.Single((await catalog.GetTreeAsync()).Entries);

        // تغییر مستقیم دیتابیس (بدون Invalidate): تا پایان مهلت، نتیجه‌ی قبلی می‌ماند
        var entity = await db.Topics.SingleAsync(t => t.Id == history.Id);
        entity.IsActive = false;
        await db.SaveChangesAsync();

        clock.Advance(TimeSpan.FromMinutes(4));
        Assert.Single((await catalog.GetTreeAsync()).Entries);

        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.Empty((await catalog.GetTreeAsync()).Entries);
    }

    [Fact]
    public async Task Invalidate_ForcesAFreshRead()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await BrowseTestData.AddTopicAsync(db, "تاریخ");

        using var provider = BuildProvider(database);
        var catalog = new TopicCatalog(provider.GetRequiredService<IServiceScopeFactory>(), new FakeClock(Start));
        Assert.Single((await catalog.GetTreeAsync()).Entries);

        await BrowseTestData.AddTopicAsync(db, "رسانه", sortOrder: 2);
        catalog.Invalidate();

        Assert.Equal(2, (await catalog.GetTreeAsync()).Entries.Count);
    }
}
