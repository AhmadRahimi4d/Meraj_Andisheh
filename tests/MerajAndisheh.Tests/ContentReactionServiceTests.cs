using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Identity;
using MerajAndisheh.Infrastructure.Reactions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۵: لایک و علاقه‌مندی (بخش ۶.۴ و معیارهای مرحله).</summary>
public class ContentReactionServiceTests
{
    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required FakeClock Clock { get; init; }
        public required ContentReactionService Service { get; init; }
        public required Dictionary<string, AgeGroupOption> Ages { get; init; }
        public required int UserA { get; init; }
        public required int UserB { get; init; }

        public AgeGroupOption Adult => Ages["adult"];
        public AgeGroupOption Child => Ages["child"];

        public async Task<ContentItem> AddAsync(string slug, ContentStatus status = ContentStatus.Published, int[]? ageGroupIds = null)
            => await BrowseTestData.AddContentAsync(Db, UserA, slug, "محتوای " + slug, ContentFormat.Article, new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), status, ageGroupIds: ageGroupIds);

        public async Task<int> LikeCountAsync(int contentId)
            => await Db.ContentItems.AsNoTracking().Where(c => c.Id == contentId).Select(c => c.LikeCount).SingleAsync();

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            Database.Dispose();
        }
    }

    public static async Task<int> AddUserAsync(AppDbContext db, string name)
    {
        var user = new AppUser
        {
            UserName = name + "@example.com",
            NormalizedUserName = (name + "@example.com").ToUpperInvariant(),
            DisplayName = name,
            CreatedAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    private static async Task<Fixture> CreateAsync()
    {
        var database = new SqliteTestDatabase();
        var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var userA = await TaxonomyTestData.AddCreatorAsync(db);
        var userB = await AddUserAsync(db, "member-b");
        var clock = new FakeClock(new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc));

        return new Fixture
        {
            Database = database,
            Db = db,
            Clock = clock,
            Service = new ContentReactionService(db, clock),
            Ages = await BrowseTestData.LoadAgeGroupsAsync(db),
            UserA = userA,
            UserB = userB
        };
    }

    [Fact]
    public async Task Like_TogglesOnAndOff_AndTheCounterFollows()
    {
        await using var f = await CreateAsync();
        var content = await f.AddAsync("a");

        var on = await f.Service.ToggleLikeAsync(f.UserA, "a", f.Adult);
        Assert.NotNull(on);
        Assert.True(on.IsOn);
        Assert.Equal(1, on.LikeCount);
        Assert.Equal(1, await f.LikeCountAsync(content.Id));

        var off = await f.Service.ToggleLikeAsync(f.UserA, "a", f.Adult);
        Assert.NotNull(off);
        Assert.False(off.IsOn);
        Assert.Equal(0, off.LikeCount);
        Assert.Equal(0, await f.LikeCountAsync(content.Id));
        Assert.Empty(await f.Db.Likes.ToListAsync());
    }

    [Fact]
    public async Task EachUserHasOneLike_AndCountsAddUp()
    {
        await using var f = await CreateAsync();
        var content = await f.AddAsync("a");

        await f.Service.ToggleLikeAsync(f.UserA, "a", f.Adult);
        var second = await f.Service.ToggleLikeAsync(f.UserB, "a", f.Adult);
        Assert.Equal(2, second!.LikeCount);

        await f.Service.ToggleLikeAsync(f.UserA, "a", f.Adult); // A برمی‌دارد
        Assert.Equal(1, await f.LikeCountAsync(content.Id));
        Assert.Equal(f.UserB, (await f.Db.Likes.SingleAsync()).UserId);
    }

    [Fact]
    public async Task Counter_IsRecomputedFromTheLikesTable()
    {
        await using var f = await CreateAsync();
        var content = await f.AddAsync("a");
        await f.Db.ContentItems.Where(c => c.Id == content.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.LikeCount, 99));

        var result = await f.Service.ToggleLikeAsync(f.UserA, "a", f.Adult);

        Assert.Equal(1, result!.LikeCount);
        Assert.Equal(1, await f.LikeCountAsync(content.Id));
    }

    [Fact]
    public async Task UnavailableContent_CannotBeLikedOrBookmarked()
    {
        await using var f = await CreateAsync();
        await f.AddAsync("draft", ContentStatus.Draft);
        await f.AddAsync("archived", ContentStatus.Archived);
        await f.AddAsync("teen-only", ageGroupIds: [f.Ages["teen"].Id]);

        foreach (var slug in new[] { "draft", "archived", "nope", "" })
        {
            Assert.Null(await f.Service.ToggleLikeAsync(f.UserA, slug, f.Adult));
            Assert.Null(await f.Service.ToggleBookmarkAsync(f.UserA, slug, f.Adult));
        }

        Assert.Null(await f.Service.ToggleLikeAsync(f.UserA, "teen-only", f.Child));
        Assert.Null(await f.Service.ToggleBookmarkAsync(f.UserA, "teen-only", f.Child));
        Assert.NotNull(await f.Service.ToggleLikeAsync(f.UserA, "teen-only", f.Adult));
        Assert.Equal(1, await f.Db.Likes.CountAsync());
    }

    [Fact]
    public async Task State_ShowsOnlyTheCounterToVisitorsAndFlagsToTheUser()
    {
        await using var f = await CreateAsync();
        var content = await f.AddAsync("a");
        await f.Service.ToggleLikeAsync(f.UserA, "a", f.Adult);
        await f.Service.ToggleBookmarkAsync(f.UserA, "a", f.Adult);
        await f.Service.ToggleLikeAsync(f.UserB, "a", f.Adult);

        var visitor = await f.Service.GetStateAsync(null, content.Id);
        Assert.Equal(new ReactionState(false, false, 2), visitor);

        var userA = await f.Service.GetStateAsync(f.UserA, content.Id);
        Assert.Equal(new ReactionState(true, true, 2), userA);

        var userB = await f.Service.GetStateAsync(f.UserB, content.Id);
        Assert.Equal(new ReactionState(true, false, 2), userB);
    }

    [Fact]
    public async Task Bookmark_TogglesOnAndOff()
    {
        await using var f = await CreateAsync();
        var content = await f.AddAsync("a");

        Assert.True(await f.Service.ToggleBookmarkAsync(f.UserA, "a", f.Adult));
        Assert.Single(await f.Db.Bookmarks.ToListAsync());

        Assert.False(await f.Service.ToggleBookmarkAsync(f.UserA, "a", f.Adult));
        Assert.Empty(await f.Db.Bookmarks.ToListAsync());

        await f.Service.RemoveBookmarkAsync(f.UserA, content.Id); // هرگز اضافه نمی‌کند
        Assert.Empty(await f.Db.Bookmarks.ToListAsync());
    }

    [Fact]
    public async Task Bookmarks_AreNewestFirst_OwnOnly_AndHideUnavailableContent()
    {
        await using var f = await CreateAsync();
        var a = await f.AddAsync("a");
        await f.AddAsync("b");
        await f.AddAsync("c");
        var draftLater = await f.AddAsync("later-draft");
        await f.AddAsync("teen-only", ageGroupIds: [f.Ages["teen"].Id]);

        foreach (var slug in new[] { "a", "b", "c", "later-draft", "teen-only" })
        {
            await f.Service.ToggleBookmarkAsync(f.UserA, slug, f.Adult);
            f.Clock.Advance(TimeSpan.FromMinutes(1));
        }
        await f.Service.ToggleBookmarkAsync(f.UserB, "a", f.Adult);

        // محتوا بعد از علاقه‌مندی شدن به پیش‌نویس برمی‌گردد
        await f.Db.ContentItems.Where(c => c.Id == draftLater.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ContentStatus.Draft));

        var adult = await f.Service.GetBookmarksAsync(f.UserA, f.Adult, 10);
        Assert.Equal(["teen-only", "c", "b", "a"], adult.Select(r => r.Slug).ToArray());

        var child = await f.Service.GetBookmarksAsync(f.UserA, f.Child, 10);
        Assert.Equal(["c", "b", "a"], child.Select(r => r.Slug).ToArray());

        Assert.Equal(["teen-only", "c"], (await f.Service.GetBookmarksAsync(f.UserA, f.Adult, 2)).Select(r => r.Slug).ToArray());
        Assert.Equal(["a"], (await f.Service.GetBookmarksAsync(f.UserB, f.Adult, 10)).Select(r => r.Slug).ToArray());
        Assert.Equal(a.Id, (await f.Service.GetBookmarksAsync(f.UserB, f.Adult, 10)).Single().Id);
    }
}
