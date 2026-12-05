using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Comments;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۶: ثبت، نمایش و گزارش نظرها (بخش ۳.۱۲ و معیارهای مرحله).</summary>
public class CommentServiceTests
{
    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required FakeClock Clock { get; init; }
        public required CommentService Service { get; init; }
        public required Dictionary<string, AgeGroupOption> Ages { get; init; }
        public required int Adult { get; init; }
        public required int Child { get; init; }
        public required int Other { get; init; }
        public required int Creator { get; init; }

        public AgeGroupOption AdultView => Ages["adult"];

        public async Task<ContentItem> AddContentAsync(string slug = "m", ContentStatus status = ContentStatus.Published, int[]? ageGroupIds = null)
            => await BrowseTestData.AddContentAsync(Db, Creator, slug, "محتوای " + slug, ContentFormat.Article,
                new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), status, ageGroupIds: ageGroupIds);

        public Task<CommentPostResult> PostAsync(int userId, string body, string slug = "m", AgeGroupOption? view = null)
            => Service.PostAsync(userId, slug, body, view ?? AdultView);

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
        var ages = await BrowseTestData.LoadAgeGroupsAsync(db);
        var clock = new FakeClock(new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc));

        return new Fixture
        {
            Database = database,
            Db = db,
            Clock = clock,
            Service = new CommentService(db, clock),
            Ages = ages,
            Creator = creator,
            Adult = await CommentTestData.AddUserAsync(db, "adult", ages["adult"].Id),
            Child = await CommentTestData.AddUserAsync(db, "child", ages["child"].Id),
            Other = await CommentTestData.AddUserAsync(db, "other", ages["adult"].Id)
        };
    }

    [Fact]
    public async Task SpecExample_Adult_IsPublishedAtOnce()
    {
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync();

        var result = await f.PostAsync(f.Adult, "  نظر خوبی بود  ");

        Assert.Equal(CommentPostStatus.Created, result.Status);
        Assert.Equal(CommentStatus.Published, result.CommentStatus);

        var visitor = await f.Service.GetForContentAsync(content.Id, null, false);
        var shown = Assert.Single(visitor);
        Assert.Equal("نظر خوبی بود", shown.Body); // تمیز شده
        Assert.Equal("adult", shown.AuthorName);
        Assert.False(shown.IsPending);
    }

    [Fact]
    public async Task SpecExample_Child_IsPending_AndOnlyTheAuthorAndModeratorsSeeIt()
    {
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync();

        var result = await f.PostAsync(f.Child, "سلام");
        Assert.Equal(CommentStatus.Pending, result.CommentStatus);

        Assert.Empty(await f.Service.GetForContentAsync(content.Id, null, false));
        Assert.Empty(await f.Service.GetForContentAsync(content.Id, f.Other, false));

        var own = Assert.Single(await f.Service.GetForContentAsync(content.Id, f.Child, false));
        Assert.True(own.IsPending);
        Assert.True(own.IsOwn);

        var moderator = Assert.Single(await f.Service.GetForContentAsync(content.Id, f.Other, true));
        Assert.True(moderator.IsPending);
        Assert.False(moderator.IsOwn);
    }

    [Fact]
    public async Task ChildIsDecidedByTheProfileAgeGroup_NotByTheViewersCookieGroup_AndStoredInTheComment()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync();

        // پروفایل کودک؛ کوکی/رده‌ی مشاهده «بزرگسال»
        var result = await f.PostAsync(f.Child, "سلام", view: f.Ages["adult"]);

        Assert.Equal(CommentStatus.Pending, result.CommentStatus);
        Assert.Equal(f.Ages["child"].Id, (await f.Db.Comments.AsNoTracking().SingleAsync()).AuthorAgeGroupId);

        // کاربر رده‌ی پروفایلش را بزرگ‌تر می‌کند ← نظر بعدی منتشر می‌شود (نظر قبلی همچنان کودک ثبت شده)
        await f.Db.Users.Where(u => u.Id == f.Child).ExecuteUpdateAsync(s => s.SetProperty(u => u.AgeGroupId, (int?)f.Ages["adult"].Id));
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        var later = await f.PostAsync(f.Child, "دوباره سلام");

        Assert.Equal(CommentStatus.Published, later.CommentStatus);
        var rows = await f.Db.Comments.AsNoTracking().OrderBy(c => c.Id).ToListAsync();
        Assert.Equal(f.Ages["child"].Id, rows[0].AuthorAgeGroupId);
        Assert.Equal(f.Ages["adult"].Id, rows[1].AuthorAgeGroupId);
    }

    [Fact]
    public async Task BlockedWord_SendsEvenAnAdultsCommentToTheQueue()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync();
        f.Db.BlockedWords.Add(new BlockedWord { Word = CommentRules.NormalizeBlockedWord("بدکلمه")! });
        await f.Db.SaveChangesAsync();

        var blocked = await f.PostAsync(f.Adult, "این یک ك بدكلمه است"); // «ك» عربی هم نرمال می‌شود
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        var fine = await f.PostAsync(f.Adult, "این یک نظر سالم است");

        Assert.Equal(CommentStatus.Pending, blocked.CommentStatus);
        Assert.Equal(CommentStatus.Published, fine.CommentStatus);
    }

    [Fact]
    public async Task EmptyLongAndLinkedComments_AreRejectedAndNotSaved()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync();

        Assert.Equal(CommentPostStatus.Empty, (await f.PostAsync(f.Adult, "   ")).Status);
        Assert.Equal(CommentPostStatus.HasLink, (await f.PostAsync(f.Adult, "ببین https://example.org")).Status);
        Assert.Equal(CommentPostStatus.HasLink, (await f.PostAsync(f.Adult, "ببین www.example")).Status);
        Assert.Equal(CommentPostStatus.TooLong, (await f.PostAsync(f.Adult, new string('م', 1001))).Status);
        Assert.Equal(CommentPostStatus.Created, (await f.PostAsync(f.Adult, new string('م', 1000))).Status);

        Assert.Equal(1, await f.Db.Comments.CountAsync());
    }

    [Fact]
    public async Task MaxLength_ComesFromTheSiteSetting()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync();

        Assert.Equal(1000, await f.Service.GetMaxLengthAsync()); // بدون تنظیم: پیش‌فرض

        f.Db.SiteSettings.Add(new SiteSetting { Key = SiteSettingKeys.CommentsMaxLength, Value = "50" });
        await f.Db.SaveChangesAsync();

        Assert.Equal(50, await f.Service.GetMaxLengthAsync());
        Assert.Equal(CommentPostStatus.TooLong, (await f.PostAsync(f.Adult, new string('م', 51))).Status);
        Assert.Equal(CommentPostStatus.Created, (await f.PostAsync(f.Adult, new string('م', 50))).Status);
    }

    [Fact]
    public async Task SixthCommentInAnHour_IsRejected_ThenAllowedAfterTheHour()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync();

        for (var i = 1; i <= 5; i++)
        {
            Assert.Equal(CommentPostStatus.Created, (await f.PostAsync(f.Adult, "نظر " + i)).Status);
            f.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        Assert.Equal(CommentPostStatus.RateLimited, (await f.PostAsync(f.Adult, "نظر ششم")).Status);
        Assert.Equal(CommentPostStatus.Created, (await f.PostAsync(f.Other, "کاربر دیگر")).Status); // سقف برای هر کاربر جداست
        Assert.Equal(5, await f.Db.Comments.CountAsync(c => c.UserId == f.Adult));

        f.Clock.Advance(TimeSpan.FromMinutes(61));
        Assert.Equal(CommentPostStatus.Created, (await f.PostAsync(f.Adult, "بعد از یک ساعت")).Status);
    }

    [Fact]
    public async Task UnavailableContent_CannotBeCommentedOn()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync("draft", ContentStatus.Draft);
        await f.AddContentAsync("archived", ContentStatus.Archived);
        await f.AddContentAsync("teen-only", ageGroupIds: [f.Ages["teen"].Id]);

        Assert.Equal(CommentPostStatus.ContentNotFound, (await f.PostAsync(f.Adult, "x", "draft")).Status);
        Assert.Equal(CommentPostStatus.ContentNotFound, (await f.PostAsync(f.Adult, "x", "archived")).Status);
        Assert.Equal(CommentPostStatus.ContentNotFound, (await f.PostAsync(f.Adult, "x", "nope")).Status);
        Assert.Equal(CommentPostStatus.ContentNotFound, (await f.PostAsync(f.Child, "x", "teen-only", f.Ages["child"])).Status);
        Assert.Equal(CommentPostStatus.UserNotFound, (await f.PostAsync(9999, "x", "draft")).Status);
        Assert.Empty(await f.Db.Comments.ToListAsync());
    }

    [Fact]
    public async Task HiddenComments_AreNeverShown_AndTheListIsOldestFirst()
    {
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync();

        await f.PostAsync(f.Adult, "اول");
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        await f.PostAsync(f.Other, "دوم");
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        await f.PostAsync(f.Adult, "سوم");

        var hiddenId = (await f.Db.Comments.AsNoTracking().OrderBy(c => c.Id).Skip(1).FirstAsync()).Id;
        await f.Db.Comments.Where(c => c.Id == hiddenId).ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, CommentStatus.Hidden));

        var forVisitor = await f.Service.GetForContentAsync(content.Id, null, false);
        var forModerator = await f.Service.GetForContentAsync(content.Id, f.Other, true);

        Assert.Equal(["اول", "سوم"], forVisitor.Select(c => c.Body).ToArray());
        Assert.Equal(["اول", "سوم"], forModerator.Select(c => c.Body).ToArray());
    }

    [Fact]
    public async Task CommentOfADeletedUser_StaysWithoutAName()
    {
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync();
        await f.PostAsync(f.Adult, "ماندگار");

        await f.Db.Comments.ExecuteUpdateAsync(s => s.SetProperty(c => c.UserId, (int?)null));

        var shown = Assert.Single(await f.Service.GetForContentAsync(content.Id, null, false));
        Assert.Null(shown.AuthorName);
        Assert.Equal("ماندگار", shown.Body);
    }

    [Fact]
    public async Task Report_IsSavedOncePerUserAndComment()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync();
        await f.PostAsync(f.Adult, "نظر");
        var commentId = (await f.Db.Comments.AsNoTracking().SingleAsync()).Id;

        Assert.True(await f.Service.ReportAsync(f.Other, commentId, " توهین "));
        Assert.True(await f.Service.ReportAsync(f.Other, commentId, "دوباره")); // تکراری بی‌صدا
        Assert.True(await f.Service.ReportAsync(f.Child, commentId, null));      // دلیل اختیاری است

        var reports = await f.Db.CommentReports.AsNoTracking().OrderBy(r => r.Id).ToListAsync();
        Assert.Equal(2, reports.Count);
        Assert.Equal("توهین", reports[0].Reason);
        Assert.Equal(string.Empty, reports[1].Reason);
        Assert.Equal(f.Clock.UtcNow, reports[0].CreatedAt);
    }

    [Fact]
    public async Task Report_RejectsOwnPendingUnknownAndTooLongReasons()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync();
        await f.PostAsync(f.Adult, "نظر من");
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        await f.PostAsync(f.Child, "نظر کودک"); // در انتظار
        var comments = await f.Db.Comments.AsNoTracking().OrderBy(c => c.Id).ToListAsync();

        Assert.False(await f.Service.ReportAsync(f.Adult, comments[0].Id, "x"));                 // نظر خودش
        Assert.False(await f.Service.ReportAsync(f.Other, comments[1].Id, "x"));                 // در انتظار
        Assert.False(await f.Service.ReportAsync(f.Other, 9999, "x"));                           // ناموجود
        Assert.False(await f.Service.ReportAsync(f.Other, comments[0].Id, new string('م', 301))); // دلیل بلند
        Assert.Empty(await f.Db.CommentReports.ToListAsync());
    }
}
