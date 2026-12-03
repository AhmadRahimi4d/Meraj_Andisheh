using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۳: ثبت بازدید با قاعده‌ی ۳۰ دقیقه روی دیتابیس (بخش ۳.۹).</summary>
public class ViewTrackerTests
{
    private const string Browser = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";

    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required FakeClock Clock { get; init; }
        public required ViewTracker Tracker { get; init; }
        public required int CreatorId { get; init; }
        public required int ContentId { get; init; }
        public required int OtherContentId { get; init; }
        public required Dictionary<string, AgeGroupOption> Ages { get; init; }

        public ViewTrackRequest Request(Guid visitor, int? contentId = null, int? userId = null, string? userAgent = Browser, int? ageGroupId = null, int? topicId = null)
            => new(contentId ?? ContentId, visitor, userId, ageGroupId, topicId, userAgent);

        public async Task<int> ViewCountAsync(int contentId)
            => await Db.ContentItems.AsNoTracking().Where(c => c.Id == contentId).Select(c => c.ViewCount).SingleAsync();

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
        var creatorId = await TaxonomyTestData.AddCreatorAsync(db);

        var content = await BrowseTestData.AddContentAsync(db, creatorId, "m", "محتوای M", ContentFormat.Video, BrowseTestData.Now);
        var other = await BrowseTestData.AddContentAsync(db, creatorId, "n", "محتوای N", ContentFormat.Video, BrowseTestData.Now);

        var clock = new FakeClock(new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc));

        return new Fixture
        {
            Database = database,
            Db = db,
            Clock = clock,
            Tracker = new ViewTracker(db, clock),
            CreatorId = creatorId,
            ContentId = content.Id,
            OtherContentId = other.Id,
            Ages = await BrowseTestData.LoadAgeGroupsAsync(db)
        };
    }

    [Fact]
    public async Task SpecExample_1000_1015_1040_CountsExactlyTwo()
    {
        await using var f = await CreateAsync();
        var visitor = Guid.NewGuid();

        var first = await f.Tracker.TrackAsync(f.Request(visitor));
        f.Clock.Advance(TimeSpan.FromMinutes(15));
        var second = await f.Tracker.TrackAsync(f.Request(visitor));
        f.Clock.Advance(TimeSpan.FromMinutes(25));
        var third = await f.Tracker.TrackAsync(f.Request(visitor));

        Assert.Equal(ViewTrackOutcome.Counted, first);
        Assert.Equal(ViewTrackOutcome.RecordedNotCounted, second);
        Assert.Equal(ViewTrackOutcome.Counted, third);

        Assert.Equal(2, await f.ViewCountAsync(f.ContentId));

        var events = await f.Db.ViewEvents.AsNoTracking().OrderBy(e => e.OccurredAt).ToListAsync();
        Assert.Equal(3, events.Count); // همه‌ی بازدیدها ثبت می‌شوند
        Assert.Equal([true, false, true], events.Select(e => e.IsCounted).ToArray());
        Assert.Equal(2, events.Count(e => e.IsCounted));
    }

    [Fact]
    public async Task ViewExactly30MinutesAfterTheLastCountedOne_IsCounted()
    {
        await using var f = await CreateAsync();
        var visitor = Guid.NewGuid();

        await f.Tracker.TrackAsync(f.Request(visitor));
        f.Clock.Advance(TimeSpan.FromMinutes(30));
        var outcome = await f.Tracker.TrackAsync(f.Request(visitor));

        Assert.Equal(ViewTrackOutcome.Counted, outcome);
        Assert.Equal(2, await f.ViewCountAsync(f.ContentId));
    }

    [Fact]
    public async Task DifferentVisitors_AreCountedSeparately()
    {
        await using var f = await CreateAsync();

        await f.Tracker.TrackAsync(f.Request(Guid.NewGuid()));
        await f.Tracker.TrackAsync(f.Request(Guid.NewGuid()));

        Assert.Equal(2, await f.ViewCountAsync(f.ContentId));
    }

    [Fact]
    public async Task SameVisitor_DifferentContent_IsCountedSeparately()
    {
        await using var f = await CreateAsync();
        var visitor = Guid.NewGuid();

        await f.Tracker.TrackAsync(f.Request(visitor));
        await f.Tracker.TrackAsync(f.Request(visitor, contentId: f.OtherContentId));

        Assert.Equal(1, await f.ViewCountAsync(f.ContentId));
        Assert.Equal(1, await f.ViewCountAsync(f.OtherContentId));
    }

    [Fact]
    public async Task Bots_AreNotRecordedAtAll()
    {
        await using var f = await CreateAsync();

        var outcome = await f.Tracker.TrackAsync(f.Request(Guid.NewGuid(), userAgent: "Mozilla/5.0 (compatible; Googlebot/2.1)"));
        var empty = await f.Tracker.TrackAsync(f.Request(Guid.NewGuid(), userAgent: null));

        Assert.Equal(ViewTrackOutcome.IgnoredBot, outcome);
        Assert.Equal(ViewTrackOutcome.IgnoredBot, empty);
        Assert.Empty(await f.Db.ViewEvents.ToListAsync());
        Assert.Equal(0, await f.ViewCountAsync(f.ContentId));
    }

    [Fact]
    public async Task SameLoggedInUser_OnAnotherBrowser_IsNotCountedAgainInsideTheWindow()
    {
        await using var f = await CreateAsync();

        var first = await f.Tracker.TrackAsync(f.Request(Guid.NewGuid(), userId: f.CreatorId));
        f.Clock.Advance(TimeSpan.FromMinutes(5));
        var second = await f.Tracker.TrackAsync(f.Request(Guid.NewGuid(), userId: f.CreatorId));

        Assert.Equal(ViewTrackOutcome.Counted, first);
        Assert.Equal(ViewTrackOutcome.RecordedNotCounted, second);
        Assert.Equal(1, await f.ViewCountAsync(f.ContentId));
    }

    [Fact]
    public async Task Event_StoresVisitorUserAgeGroupAndPrimaryTopic()
    {
        await using var f = await CreateAsync();
        var topic = await BrowseTestData.AddTopicAsync(f.Db, "تاریخ");
        var visitor = Guid.NewGuid();
        var teen = f.Ages["teen"];

        await f.Tracker.TrackAsync(f.Request(visitor, userId: f.CreatorId, ageGroupId: teen.Id, topicId: topic.Id));

        var saved = await f.Db.ViewEvents.AsNoTracking().SingleAsync();
        Assert.Equal(f.ContentId, saved.ContentId);
        Assert.Equal(visitor, saved.VisitorId);
        Assert.Equal(f.CreatorId, saved.UserId);
        Assert.Equal(teen.Id, saved.AgeGroupId);
        Assert.Equal(topic.Id, saved.PrimaryTopicId);
        Assert.True(saved.IsCounted);
        Assert.Equal(f.Clock.UtcNow, saved.OccurredAt);
    }

    [Fact]
    public async Task EventWithoutUserAgeGroupOrTopic_IsStored()
    {
        await using var f = await CreateAsync();

        await f.Tracker.TrackAsync(f.Request(Guid.NewGuid()));

        var saved = await f.Db.ViewEvents.AsNoTracking().SingleAsync();
        Assert.Null(saved.UserId);
        Assert.Null(saved.AgeGroupId);
        Assert.Null(saved.PrimaryTopicId);
    }
}
