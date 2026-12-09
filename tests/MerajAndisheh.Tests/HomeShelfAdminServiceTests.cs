using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Home;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۸: مدیریت قفسه‌های صفحه‌ی اصلی.</summary>
public class HomeShelfAdminServiceTests
{
    private const int Actor = 1;

    private static HomeShelfAdminService Create(MerajAndisheh.Infrastructure.Data.AppDbContext db)
        => new(db, NullLogger<HomeShelfAdminService>.Instance);

    [Fact]
    public async Task Create_TrimsTheTitle_AndAppendsToTheEnd()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = Create(db);

        await service.SaveAsync(new HomeShelfSaveRequest(null, "  تازه‌ترین‌ها ", HomeShelfType.Latest, null, true), Actor);
        await service.SaveAsync(new HomeShelfSaveRequest(null, "ویژه", HomeShelfType.Featured, null, false), Actor);

        var rows = await service.ListAsync();
        Assert.Equal(new[] { "تازه‌ترین‌ها", "ویژه" }, rows.Select(r => r.Title).ToArray());
        Assert.Equal(new[] { 1, 2 }, rows.Select(r => r.SortOrder).ToArray());
        Assert.True(rows[0].IsVisible);
        Assert.False(rows[1].IsVisible);
    }

    [Fact]
    public async Task ByTopic_NeedsAnExistingTopic_AndOtherTypesDropTheTopic()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var topic = await BrowseTestData.AddTopicAsync(db, "تاریخ");
        var service = Create(db);

        Assert.Equal(HomeError.TopicRequired, (await service.SaveAsync(new HomeShelfSaveRequest(null, "تاریخ", HomeShelfType.ByTopic, null, true), Actor)).Error);
        Assert.Equal(HomeError.TopicNotFound, (await service.SaveAsync(new HomeShelfSaveRequest(null, "تاریخ", HomeShelfType.ByTopic, 999, true), Actor)).Error);
        Assert.Empty(await db.HomeShelves.ToListAsync());

        var id = (await service.SaveAsync(new HomeShelfSaveRequest(null, "تاریخ", HomeShelfType.ByTopic, topic.Id, true), Actor)).Id!.Value;
        var row = (await service.GetAsync(id))!;
        Assert.Equal(topic.Id, row.TopicId);
        Assert.Equal("تاریخ", row.TopicName);

        // تغییر نوع به «تازه‌ترین‌ها» موضوع را برمی‌دارد
        await service.SaveAsync(new HomeShelfSaveRequest(id, "تاریخ", HomeShelfType.Latest, topic.Id, true), Actor);
        Assert.Null((await service.GetAsync(id))!.TopicId);
    }

    [Fact]
    public async Task InvalidTitles_AndUnknownShelves_AreRejected()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = Create(db);

        Assert.Equal(HomeError.TitleRequired, (await service.SaveAsync(new HomeShelfSaveRequest(null, "  ", HomeShelfType.Latest, null, true), Actor)).Error);
        Assert.Equal(HomeError.TitleTooLong, (await service.SaveAsync(new HomeShelfSaveRequest(null, new string('ا', 151), HomeShelfType.Latest, null, true), Actor)).Error);
        Assert.Equal(HomeError.NotFound, (await service.SaveAsync(new HomeShelfSaveRequest(999, "عنوان", HomeShelfType.Latest, null, true), Actor)).Error);
        Assert.Equal(HomeError.NotFound, (await service.SaveAsync(new HomeShelfSaveRequest(null, "عنوان", (HomeShelfType)99, null, true), Actor)).Error);
        Assert.Empty(await db.HomeShelves.ToListAsync());
    }

    [Fact]
    public async Task Move_SetVisible_AndDelete_Work()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = Create(db);
        var a = (await service.SaveAsync(new HomeShelfSaveRequest(null, "الف", HomeShelfType.Latest, null, true), Actor)).Id!.Value;
        var b = (await service.SaveAsync(new HomeShelfSaveRequest(null, "ب", HomeShelfType.Latest, null, true), Actor)).Id!.Value;

        await service.MoveAsync(b, -1);
        Assert.Equal(new[] { "ب", "الف" }, (await service.ListAsync()).Select(r => r.Title).ToArray());
        Assert.True((await service.MoveAsync(b, -1)).Succeeded); // اولی؛ بی‌اثر
        Assert.Equal(HomeError.NotFound, (await service.MoveAsync(999, 1)).Error);

        await service.SetVisibleAsync(a, false);
        Assert.False((await service.GetAsync(a))!.IsVisible);
        Assert.Equal(HomeError.NotFound, (await service.SetVisibleAsync(999, true)).Error);

        Assert.True((await service.DeleteAsync(a, Actor)).Succeeded);
        Assert.Equal(new[] { "ب" }, (await service.ListAsync()).Select(r => r.Title).ToArray());
        Assert.Equal(HomeError.NotFound, (await service.DeleteAsync(a, Actor)).Error);
    }

    [Fact]
    public async Task DeletingATopic_LeavesTheShelfWithoutATopic()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var topic = await BrowseTestData.AddTopicAsync(db, "موقت");
        var service = Create(db);
        var id = (await service.SaveAsync(new HomeShelfSaveRequest(null, "موقت", HomeShelfType.ByTopic, topic.Id, true), Actor)).Id!.Value;

        db.Topics.Remove(topic);
        await db.SaveChangesAsync();

        Assert.Null((await service.GetAsync(id))!.TopicId);
    }
}
