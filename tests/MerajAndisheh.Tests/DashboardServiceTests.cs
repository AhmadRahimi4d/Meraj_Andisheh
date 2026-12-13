using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Dashboard;
using MerajAndisheh.Infrastructure.Data;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۹: آمار پایه‌ی داشبورد از ViewEvent و DownloadEvent.</summary>
public class DashboardServiceTests
{
    // تهران: ۱۰ دسامبر ۱۵:۳۰
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required DashboardService Service { get; init; }
        public required int Creator { get; init; }
        public required int Member { get; init; }
        public required int OtherMember { get; init; }

        public DashboardRange Range(string preset = "30") => DashboardRangeRules.Resolve(preset, null, null, Now).Range;

        public Task<DashboardData> GetAsync(string preset = "30") => Service.GetAsync(Range(preset));

        public Task<ContentItem> AddContentAsync(string slug, ContentStatus status = ContentStatus.Published)
            => BrowseTestData.AddContentAsync(Db, Creator, slug, "عنوان " + slug, ContentFormat.Article, Now.AddDays(-60), status);

        public async Task AddViewAsync(int contentId, DateTime at, Guid? visitor = null, int? userId = null, bool counted = true)
        {
            Db.ViewEvents.Add(new ViewEvent
            {
                ContentId = contentId,
                VisitorId = visitor ?? Guid.NewGuid(),
                UserId = userId,
                OccurredAt = at,
                IsCounted = counted
            });
            await Db.SaveChangesAsync();
        }

        public async Task AddDownloadAsync(int contentId, DateTime at, DownloadKind kind = DownloadKind.File, int? userId = null)
        {
            Db.DownloadEvents.Add(new DownloadEvent { ContentId = contentId, Kind = kind, UserId = userId, OccurredAt = at });
            await Db.SaveChangesAsync();
        }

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
        var creator = await TaxonomyTestData.AddCreatorAsync(db);

        return new Fixture
        {
            Database = database,
            Db = db,
            Service = new DashboardService(db),
            Creator = creator,
            Member = await CommentTestData.AddUserAsync(db, "member", null),
            OtherMember = await CommentTestData.AddUserAsync(db, "other", null)
        };
    }

    [Fact]
    public async Task SpecCriterion_ThreeVisitorsAndTenViews_ShowThreeTenAndThreePointThree()
    {
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync("a");
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        // ۳ بازدیدکننده (دو ناشناس و یک کاربر) و ۱۰ بازدید شمرده‌شده
        for (var i = 0; i < 4; i++) await f.AddViewAsync(content.Id, Now.AddHours(-i - 1), visitor: first);
        for (var i = 0; i < 3; i++) await f.AddViewAsync(content.Id, Now.AddHours(-i - 1), visitor: second);
        for (var i = 0; i < 3; i++) await f.AddViewAsync(content.Id, Now.AddHours(-i - 1), userId: f.Member);

        // نویز: بازدید غیرشمرده (رفرش) نباید چیزی عوض کند
        await f.AddViewAsync(content.Id, Now.AddHours(-1), visitor: Guid.NewGuid(), counted: false);

        var summary = (await f.GetAsync()).Summary;

        Assert.Equal(3, summary.UniqueVisitors);
        Assert.Equal(10, summary.Views);
        Assert.Equal(3.3, summary.AverageViewsPerVisitor);
    }

    [Fact]
    public async Task AUserSignedInOnTwoBrowsers_IsOnePerson_ButSignedInAndAnonymousAreTwo()
    {
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync("a");
        var browser = Guid.NewGuid();

        await f.AddViewAsync(content.Id, Now.AddHours(-1), userId: f.Member);
        await f.AddViewAsync(content.Id, Now.AddHours(-2), userId: f.Member); // مرورگر دیگر، همان کاربر
        await f.AddViewAsync(content.Id, Now.AddHours(-3), visitor: browser); // ناشناس
        await f.AddViewAsync(content.Id, Now.AddHours(-4), visitor: browser, userId: f.OtherMember); // کاربر دیگر با همان مرورگر

        var summary = (await f.GetAsync()).Summary;

        Assert.Equal(3, summary.UniqueVisitors);
        Assert.Equal(4, summary.Views);
    }

    [Fact]
    public async Task AnEmptySite_ShowsZerosAndNoAverage()
    {
        await using var f = await CreateAsync();

        var data = await f.GetAsync();

        Assert.Equal(new DashboardSummary(0, 0, null, 0, 0), data.Summary);
        Assert.Empty(data.TopViewed);
        Assert.Empty(data.TopDownloaded);
        Assert.Equal(30, data.Days.Count);
        Assert.All(data.Days, d => Assert.Equal(0, d.Views));
    }

    [Fact]
    public async Task TheRangeFilter_CountsOnlyEventsInsideIt_WithTehranDayBoundaries()
    {
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync("a");
        var range7 = f.Range("7"); // از ۴ تا ۱۰ دسامبر تهران

        await f.AddViewAsync(content.Id, range7.FromUtc!.Value); // دقیقاً آغاز بازه ← داخل
        await f.AddViewAsync(content.Id, range7.FromUtc.Value.AddTicks(-1)); // یک لحظه قبل ← بیرون
        await f.AddViewAsync(content.Id, range7.ToUtcExclusive.AddTicks(-1)); // آخرین لحظه ← داخل
        await f.AddViewAsync(content.Id, range7.ToUtcExclusive); // پس از بازه ← بیرون

        Assert.Equal(2, (await f.GetAsync("7")).Summary.Views);

        // «همه» تا پایان امروز است؛ فقط رویداد پس از آن (فردا) بیرون می‌ماند
        Assert.Equal(3, (await f.GetAsync("all")).Summary.Views);
    }

    [Fact]
    public async Task TopViewed_IsOrderedByCountThenId_LimitedToTen_AndLinksOnlyPublishedContent()
    {
        await using var f = await CreateAsync();
        var popular = await f.AddContentAsync("popular");
        var tieA = await f.AddContentAsync("tie-a");
        var tieB = await f.AddContentAsync("tie-b");
        var archived = await f.AddContentAsync("archived", ContentStatus.Archived);

        for (var i = 0; i < 3; i++) await f.AddViewAsync(popular.Id, Now.AddHours(-1));
        for (var i = 0; i < 2; i++) await f.AddViewAsync(tieB.Id, Now.AddHours(-1));
        for (var i = 0; i < 2; i++) await f.AddViewAsync(tieA.Id, Now.AddHours(-1));
        await f.AddViewAsync(archived.Id, Now.AddHours(-1));
        await f.AddViewAsync(popular.Id, Now.AddHours(-1), counted: false); // شمرده نمی‌شود

        var top = (await f.GetAsync()).TopViewed;

        Assert.Equal(new[] { popular.Id, tieA.Id, tieB.Id, archived.Id }, top.Select(t => t.ContentId).ToArray());
        Assert.Equal(new[] { 3, 2, 2, 1 }, top.Select(t => t.Count).ToArray());
        Assert.Equal("popular", top[0].Slug);
        Assert.Equal("عنوان archived", top[3].Title);
        Assert.Null(top[3].Slug); // بایگانی‌شده: عنوان هست، لینک نه
    }

    [Fact]
    public async Task TopViewed_ShowsAtMostTenItems()
    {
        await using var f = await CreateAsync();
        for (var i = 1; i <= 12; i++)
        {
            var content = await f.AddContentAsync("c" + i);
            await f.AddViewAsync(content.Id, Now.AddHours(-1));
        }

        Assert.Equal(10, (await f.GetAsync()).TopViewed.Count);
    }

    [Fact]
    public async Task Downloads_CountFilesOnly_StoriesAreSeparate_AndTopDownloadedIgnoresStories()
    {
        await using var f = await CreateAsync();
        var a = await f.AddContentAsync("a");
        var b = await f.AddContentAsync("b");

        await f.AddDownloadAsync(a.Id, Now.AddHours(-1), userId: f.Member);
        await f.AddDownloadAsync(a.Id, Now.AddHours(-2), userId: f.OtherMember);
        await f.AddDownloadAsync(b.Id, Now.AddHours(-3), userId: f.Member);
        for (var i = 0; i < 5; i++) await f.AddDownloadAsync(b.Id, Now.AddHours(-1), DownloadKind.Story, f.Member);
        await f.AddDownloadAsync(a.Id, Now.AddDays(-40), userId: f.Member); // خارج از ۳۰ روز

        var data = await f.GetAsync();

        Assert.Equal(3, data.Summary.FileDownloads);
        Assert.Equal(5, data.Summary.StoriesCreated);
        Assert.Equal(new[] { a.Id, b.Id }, data.TopDownloaded.Select(t => t.ContentId).ToArray());
        Assert.Equal(new[] { 2, 1 }, data.TopDownloaded.Select(t => t.Count).ToArray());
    }

    [Fact]
    public async Task DailyRows_AreNewestFirst_ZeroFilled_AndSplitAtTehranMidnight()
    {
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync("a");
        var visitor = Guid.NewGuid();
        var lastMomentOfNinth = new DateTime(2026, 12, 9, 20, 29, 59, DateTimeKind.Utc); // هنوز ۹ ام تهران
        var tenth = new DateTime(2026, 12, 9, 20, 30, 0, DateTimeKind.Utc); // ۱۰ ام تهران

        await f.AddViewAsync(content.Id, lastMomentOfNinth, visitor);
        await f.AddViewAsync(content.Id, tenth, visitor);
        await f.AddViewAsync(content.Id, tenth.AddMinutes(5), userId: f.Member);
        await f.AddDownloadAsync(content.Id, tenth.AddMinutes(10), userId: f.Member);

        var days = (await f.GetAsync("7")).Days;

        Assert.Equal(7, days.Count);
        Assert.Equal(new DateOnly(2026, 12, 10), days[0].Date);
        Assert.Equal(new DashboardDayRow(new DateOnly(2026, 12, 10), 2, 2, 1), days[0]);
        Assert.Equal(new DashboardDayRow(new DateOnly(2026, 12, 9), 1, 1, 0), days[1]);
        Assert.All(days.Skip(2), d => Assert.Equal(0, d.Views));
        Assert.Equal(new DateOnly(2026, 12, 4), days[^1].Date);
    }

    [Fact]
    public async Task WeeklyRows_StartOnSaturday_AndCountOnlyEventsInsideTheRange()
    {
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync("a");

        // بازه‌ی ۷ روزه: ۴ تا ۱۰ دسامبر؛ هفته‌ی ۵ تا ۱۱ و هفته‌ی ۲۸ نوامبر تا ۴ دسامبر
        await f.AddViewAsync(content.Id, new DateTime(2026, 12, 8, 9, 0, 0, DateTimeKind.Utc));
        await f.AddViewAsync(content.Id, new DateTime(2026, 12, 6, 9, 0, 0, DateTimeKind.Utc));
        await f.AddViewAsync(content.Id, new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc)); // پنجشنبه ۴ ام: هفته‌ی قبل
        await f.AddViewAsync(content.Id, new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc)); // پیش از بازه

        var weeks = (await f.GetAsync("7")).Weeks;

        Assert.Equal(2, weeks.Count);
        Assert.Equal(new DateOnly(2026, 12, 5), weeks[0].StartDate);
        Assert.Equal(new DateOnly(2026, 12, 11), weeks[0].EndDate);
        Assert.Equal(2, weeks[0].Views);
        Assert.Equal(new DateOnly(2026, 11, 28), weeks[1].StartDate);
        Assert.Equal(1, weeks[1].Views);
    }

    [Fact]
    public async Task EveryStoredViewEvent_KeepsItsAgeGroupAndTopicColumns()
    {
        // ستون‌های AgeGroupId و PrimaryTopicId برای آمار تفکیکی مرحله‌ی ۲۷ از همین‌جا ذخیره می‌شوند
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync("a");
        var topic = await BrowseTestData.AddTopicAsync(f.Db, "تاریخ");
        var ageGroup = f.Db.AgeGroups.First();

        f.Db.ViewEvents.Add(new ViewEvent
        {
            ContentId = content.Id,
            VisitorId = Guid.NewGuid(),
            AgeGroupId = ageGroup.Id,
            PrimaryTopicId = topic.Id,
            OccurredAt = Now.AddHours(-1),
            IsCounted = true
        });
        await f.Db.SaveChangesAsync();

        var saved = f.Db.ViewEvents.Single();
        Assert.Equal(ageGroup.Id, saved.AgeGroupId);
        Assert.Equal(topic.Id, saved.PrimaryTopicId);
        Assert.Equal(1, (await f.GetAsync()).Summary.Views);
    }
}
