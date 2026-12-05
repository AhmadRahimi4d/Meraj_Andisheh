using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Comments;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۶: نظارت در پنل (صف، تأیید، پنهان، حذف، گزارش، کلمات ممنوع).</summary>
public class CommentModerationServiceTests
{
    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required FakeClock Clock { get; init; }
        public required CommentModerationService Service { get; init; }
        public required CommentService Comments { get; init; }
        public required Dictionary<string, AgeGroupOption> Ages { get; init; }
        public required int Adult { get; init; }
        public required int Child { get; init; }
        public required int Moderator { get; init; }
        public required ContentItem Content { get; init; }

        public async Task<int> PostAsync(int userId, string body, int advanceMinutes = 1)
        {
            await Comments.PostAsync(userId, Content.Slug, body, Ages["adult"]);
            Clock.Advance(TimeSpan.FromMinutes(advanceMinutes));
            return await Db.Comments.AsNoTracking().OrderByDescending(c => c.Id).Select(c => c.Id).FirstAsync();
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
        var ages = await BrowseTestData.LoadAgeGroupsAsync(db);
        var clock = new FakeClock(new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc));
        var content = await BrowseTestData.AddContentAsync(db, creator, "m", "محتوای M", ContentFormat.Article, new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));

        return new Fixture
        {
            Database = database,
            Db = db,
            Clock = clock,
            Service = new CommentModerationService(db, clock),
            Comments = new CommentService(db, clock),
            Ages = ages,
            Content = content,
            Adult = await CommentTestData.AddUserAsync(db, "adult", ages["adult"].Id),
            Child = await CommentTestData.AddUserAsync(db, "child", ages["child"].Id),
            Moderator = creator
        };
    }

    [Fact]
    public async Task Queue_ListsPendingOldestFirst_WithAuthorAgeGroupAndReportCount()
    {
        await using var f = await CreateAsync();
        var first = await f.PostAsync(f.Child, "اول کودک");
        await f.PostAsync(f.Adult, "منتشرشده");
        var third = await f.PostAsync(f.Child, "دوم کودک");
        f.Db.CommentReports.Add(new CommentReport { CommentId = first, UserId = f.Adult, Reason = "x", CreatedAt = f.Clock.UtcNow });
        await f.Db.SaveChangesAsync();

        var queue = await f.Service.GetCommentsAsync(CommentStatus.Pending, 1, 10);

        Assert.Equal(2, queue.TotalCount);
        Assert.Equal([first, third], queue.Items.Select(i => i.Id).ToArray());
        Assert.Equal("child", queue.Items[0].AuthorName);
        Assert.Equal(f.Ages["child"].Name, queue.Items[0].AuthorAgeGroupName);
        Assert.Equal("محتوای M", queue.Items[0].ContentTitle);
        Assert.Equal("m", queue.Items[0].ContentSlug);
        Assert.Equal(1, queue.Items[0].ReportCount);
        Assert.Equal(2, await f.Service.CountPendingAsync());
    }

    [Fact]
    public async Task PublishedAndHiddenTabs_AreNewestFirst_AndPaged()
    {
        await using var f = await CreateAsync();
        var ids = new List<int>();
        for (var i = 0; i < 3; i++) ids.Add(await f.PostAsync(f.Adult, "نظر " + i, advanceMinutes: 20));
        await f.Service.HideAsync(ids[0], f.Moderator);

        var published = await f.Service.GetCommentsAsync(CommentStatus.Published, 1, 1);
        Assert.Equal(2, published.TotalCount);
        Assert.Equal(2, published.TotalPages);
        Assert.Equal(ids[2], Assert.Single(published.Items).Id);

        var secondPage = await f.Service.GetCommentsAsync(CommentStatus.Published, 2, 1);
        Assert.Equal(ids[1], Assert.Single(secondPage.Items).Id);

        var hidden = await f.Service.GetCommentsAsync(CommentStatus.Hidden, 1, 10);
        Assert.Equal(ids[0], Assert.Single(hidden.Items).Id);
    }

    [Fact]
    public async Task Approve_PublishesAPendingCommentForEveryone_AndRecordsTheModerator()
    {
        await using var f = await CreateAsync();
        var id = await f.PostAsync(f.Child, "سلام");
        Assert.Empty(await f.Comments.GetForContentAsync(f.Content.Id, null, false));

        Assert.True(await f.Service.ApproveAsync(id, f.Moderator));

        var shown = Assert.Single(await f.Comments.GetForContentAsync(f.Content.Id, null, false));
        Assert.False(shown.IsPending);
        var saved = await f.Db.Comments.AsNoTracking().SingleAsync();
        Assert.Equal(CommentStatus.Published, saved.Status);
        Assert.Equal(f.Moderator, saved.ModeratedById);
        Assert.Equal(f.Clock.UtcNow, saved.ModeratedAt);
        Assert.False(await f.Service.ApproveAsync(9999, f.Moderator));
    }

    [Fact]
    public async Task Hide_RemovesFromThePublicPage_AndApproveRestoresIt()
    {
        await using var f = await CreateAsync();
        var id = await f.PostAsync(f.Adult, "سلام");

        Assert.True(await f.Service.HideAsync(id, f.Moderator));
        Assert.Empty(await f.Comments.GetForContentAsync(f.Content.Id, null, false));
        Assert.Equal(1, (await f.Service.GetCommentsAsync(CommentStatus.Hidden, 1, 10)).TotalCount); // در پنل می‌ماند

        Assert.True(await f.Service.ApproveAsync(id, f.Moderator));
        Assert.Single(await f.Comments.GetForContentAsync(f.Content.Id, null, false));
    }

    [Fact]
    public async Task Delete_RemovesTheCommentAndItsReports()
    {
        await using var f = await CreateAsync();
        var id = await f.PostAsync(f.Adult, "سلام");
        f.Db.CommentReports.Add(new CommentReport { CommentId = id, UserId = f.Child, Reason = "x", CreatedAt = f.Clock.UtcNow });
        await f.Db.SaveChangesAsync();

        Assert.True(await f.Service.DeleteAsync(id));

        Assert.Empty(await f.Db.Comments.ToListAsync());
        Assert.Empty(await f.Db.CommentReports.ToListAsync());
        Assert.False(await f.Service.DeleteAsync(id));
    }

    [Fact]
    public async Task Reports_AreListedNewestFirst_AndDismissOnlyClosesThem()
    {
        await using var f = await CreateAsync();
        var a = await f.PostAsync(f.Adult, "نظر الف");
        var b = await f.PostAsync(f.Adult, "نظر ب");
        f.Db.CommentReports.AddRange(
            new CommentReport { CommentId = a, UserId = f.Child, Reason = "دلیل ۱", CreatedAt = f.Clock.UtcNow },
            new CommentReport { CommentId = b, UserId = null, Reason = "دلیل ۲", CreatedAt = f.Clock.UtcNow.AddMinutes(5) });
        await f.Db.SaveChangesAsync();

        var reports = await f.Service.GetReportsAsync(1, 10);

        Assert.Equal(2, reports.TotalCount);
        Assert.Equal(["دلیل ۲", "دلیل ۱"], reports.Items.Select(r => r.Reason).ToArray());
        Assert.Null(reports.Items[0].ReporterName);           // گزارش‌دهنده‌ی حذف‌شده
        Assert.Equal("child", reports.Items[1].ReporterName);
        Assert.Equal("نظر ب", reports.Items[0].CommentBody);

        Assert.Equal(1, await f.Service.DismissReportsAsync(a));
        Assert.Equal(1, (await f.Service.GetReportsAsync(1, 10)).TotalCount);
        Assert.Equal(2, await f.Db.Comments.CountAsync()); // نظر دست‌نخورده می‌ماند
    }

    [Fact]
    public async Task BlockedWords_AreNormalizedUniqueAndRemovable()
    {
        await using var f = await CreateAsync();

        Assert.True(await f.Service.AddBlockedWordAsync("  كتاب بد "));
        Assert.False(await f.Service.AddBlockedWordAsync("کتاب بد"));   // همان کلمه پس از نرمال‌سازی
        Assert.False(await f.Service.AddBlockedWordAsync("   "));
        Assert.False(await f.Service.AddBlockedWordAsync(null));
        Assert.False(await f.Service.AddBlockedWordAsync(new string('ب', 101)));
        Assert.True(await f.Service.AddBlockedWordAsync("آب"));

        var words = await f.Service.GetBlockedWordsAsync();
        Assert.Equal(2, words.Count);
        Assert.Contains(words, w => w.Word == "کتاب بد");

        Assert.True(await f.Service.RemoveBlockedWordAsync(words[0].Id));
        Assert.False(await f.Service.RemoveBlockedWordAsync(words[0].Id));
        Assert.Single(await f.Service.GetBlockedWordsAsync());
    }
}
