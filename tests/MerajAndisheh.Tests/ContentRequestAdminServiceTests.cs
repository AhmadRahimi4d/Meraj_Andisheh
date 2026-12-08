using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.ContentRequests;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۷: مدیریت درخواست‌ها در پنل: وضعیت، یادداشت و لینک به محتوای منتشرشده.</summary>
public class ContentRequestAdminServiceTests
{
    private static readonly DateTime T0 = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required FakeClock Clock { get; init; }
        public required ContentRequestAdminService Service { get; init; }
        public required Dictionary<string, AgeGroupOption> Ages { get; init; }
        public required int Member { get; init; }
        public required int Creator { get; init; }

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
        var clock = new FakeClock(T0.AddDays(5));

        return new Fixture
        {
            Database = database,
            Db = db,
            Clock = clock,
            Service = new ContentRequestAdminService(db, clock),
            Ages = ages,
            Creator = creator,
            Member = await CommentTestData.AddUserAsync(db, "member", ages["child"].Id)
        };
    }

    [Fact]
    public async Task GetList_FiltersByStatus_AndSubmittedAreOldestFirst()
    {
        await using var f = await CreateAsync();
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "جدیدتر", createdAt: T0.AddHours(2));
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "قدیمی‌تر", createdAt: T0);
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "در حال انجام", ContentRequestStatus.InProgress, T0.AddHours(1));
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "انجام‌شده", ContentRequestStatus.Done, T0.AddHours(3));

        var submitted = await f.Service.GetListAsync(ContentRequestStatus.Submitted, null, 1, 20);
        Assert.Equal(new[] { "قدیمی‌تر", "جدیدتر" }, submitted.Items.Select(r => r.Title).ToArray());
        Assert.Equal(2, submitted.TotalCount);

        var done = await f.Service.GetListAsync(ContentRequestStatus.Done, null, 1, 20);
        Assert.Equal("انجام‌شده", Assert.Single(done.Items).Title);

        // «همه»: جدیدترین اول
        var all = await f.Service.GetListAsync(null, null, 1, 20);
        Assert.Equal(4, all.TotalCount);
        Assert.Equal("انجام‌شده", all.Items[0].Title);
        Assert.Equal("قدیمی‌تر", all.Items[^1].Title);
    }

    [Fact]
    public async Task GetList_SearchesTheTitle_AndPages()
    {
        await using var f = await CreateAsync();
        for (var i = 1; i <= 5; i++)
        {
            await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "فیلم " + i, createdAt: T0.AddMinutes(i));
        }
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "کتاب", createdAt: T0.AddMinutes(10));

        var found = await f.Service.GetListAsync(null, "  فیلم ", 1, 20);
        Assert.Equal(5, found.TotalCount);

        var pageTwo = await f.Service.GetListAsync(null, "فیلم", 2, 2);
        Assert.Equal(2, pageTwo.Items.Count);
        Assert.Equal(3, pageTwo.TotalPages);
        Assert.Equal(2, pageTwo.Page);
    }

    [Fact]
    public async Task GetList_ShowsAMissingAuthorAsNull_AndTheLinkedTitle()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "done-content", "محتوای تولیدشده", ContentFormat.Article, T0);
        await ContentRequestTestData.AddRequestAsync(f.Db, null, "حساب حذف‌شده", ContentRequestStatus.Done, linkedContentId: content.Id);
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "عادی", ContentRequestStatus.Done);

        var rows = (await f.Service.GetListAsync(ContentRequestStatus.Done, null, 1, 20)).Items.ToDictionary(r => r.Title);

        Assert.Null(rows["حساب حذف‌شده"].AuthorName);
        Assert.Equal("محتوای تولیدشده", rows["حساب حذف‌شده"].LinkedTitle);
        Assert.Equal("member", rows["عادی"].AuthorName);
        Assert.Null(rows["عادی"].LinkedTitle);
    }

    [Fact]
    public async Task CountSubmitted_CountsOnlySubmitted()
    {
        await using var f = await CreateAsync();
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف");
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "ب");
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "ج", ContentRequestStatus.InProgress);

        Assert.Equal(2, await f.Service.CountSubmittedAsync());
    }

    [Fact]
    public async Task Get_ReturnsTheDetailWithAuthorAndAgeGroup_AndNullForUnknown()
    {
        await using var f = await CreateAsync();
        var request = await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "جزئیات");

        var detail = await f.Service.GetAsync(request.Id);

        Assert.NotNull(detail);
        Assert.Equal("جزئیات", detail!.Title);
        Assert.Equal("member", detail.AuthorName);
        Assert.False(string.IsNullOrWhiteSpace(detail.AuthorAgeGroupName));
        Assert.Null(detail.LinkedContentId);

        Assert.Null(await f.Service.GetAsync(9999));
    }

    [Fact]
    public async Task Get_GivesTheSlugOnlyForPublishedLinkedContent()
    {
        await using var f = await CreateAsync();
        var published = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "pub", "منتشرشده", ContentFormat.Article, T0);
        var archived = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "arc", "بایگانی", ContentFormat.Article, T0, ContentStatus.Archived);
        var one = await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف", ContentRequestStatus.Done, linkedContentId: published.Id);
        var two = await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "ب", ContentRequestStatus.Done, linkedContentId: archived.Id);

        var first = await f.Service.GetAsync(one.Id);
        var second = await f.Service.GetAsync(two.Id);

        Assert.Equal("pub", first!.LinkedSlug);
        Assert.Equal("بایگانی", second!.LinkedTitle);
        Assert.Null(second.LinkedSlug);
    }

    [Fact]
    public async Task Update_SetsStatusAndNote_AndTouchesUpdatedAt()
    {
        await using var f = await CreateAsync();
        var request = await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف");

        var result = await f.Service.UpdateAsync(request.Id, ContentRequestStatus.InProgress, "  در حال بررسی  ");

        Assert.Equal(ContentRequestUpdateResult.Updated, result);
        var saved = await f.Db.ContentRequests.AsNoTracking().SingleAsync();
        Assert.Equal(ContentRequestStatus.InProgress, saved.Status);
        Assert.Equal("در حال بررسی", saved.AdminNote);
        Assert.Equal(f.Clock.UtcNow, saved.UpdatedAt);
        Assert.Equal(T0, saved.CreatedAt);
    }

    [Fact]
    public async Task Update_WithAnEmptyNote_ClearsIt()
    {
        await using var f = await CreateAsync();
        var request = await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف", note: "قبلی");

        await f.Service.UpdateAsync(request.Id, ContentRequestStatus.Submitted, "   ");

        Assert.Null((await f.Db.ContentRequests.AsNoTracking().SingleAsync()).AdminNote);
    }

    [Fact]
    public async Task Update_RejectsATooLongNote_AndChangesNothing()
    {
        await using var f = await CreateAsync();
        var request = await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف");

        var result = await f.Service.UpdateAsync(request.Id, ContentRequestStatus.Done, new string('ن', 1001));

        Assert.Equal(ContentRequestUpdateResult.NoteTooLong, result);
        var saved = await f.Db.ContentRequests.AsNoTracking().SingleAsync();
        Assert.Equal(ContentRequestStatus.Submitted, saved.Status);
        Assert.Null(saved.AdminNote);
    }

    [Fact]
    public async Task Update_OfAnUnknownRequest_IsNotFound()
    {
        await using var f = await CreateAsync();

        Assert.Equal(ContentRequestUpdateResult.NotFound, await f.Service.UpdateAsync(9999, ContentRequestStatus.Done, null));
    }

    [Fact]
    public async Task SpecCriterion_ADoneRequestCanBeLinkedToPublishedContent_AndTheLinkSurvivesNoteEdits()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "made", "محتوای ساخته‌شده", ContentFormat.Article, T0);
        var request = await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف");

        await f.Service.UpdateAsync(request.Id, ContentRequestStatus.Done, null);
        Assert.Equal(ContentRequestLinkResult.Linked, await f.Service.LinkContentAsync(request.Id, content.Id));

        // ذخیره‌ی دوباره‌ی وضعیت «انجام‌شده» (فقط یادداشت عوض شد) لینک را برنمی‌دارد
        await f.Service.UpdateAsync(request.Id, ContentRequestStatus.Done, "ممنون از پیشنهادتان");

        var saved = await f.Db.ContentRequests.AsNoTracking().SingleAsync();
        Assert.Equal(content.Id, saved.LinkedContentId);
        Assert.Equal("ممنون از پیشنهادتان", saved.AdminNote);
    }

    [Theory]
    [InlineData(ContentRequestStatus.Submitted)]
    [InlineData(ContentRequestStatus.InProgress)]
    [InlineData(ContentRequestStatus.Rejected)]
    public async Task Link_IsRefused_WhenTheRequestIsNotDone(ContentRequestStatus status)
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "made", "محتوا", ContentFormat.Article, T0);
        var request = await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف", status);

        Assert.Equal(ContentRequestLinkResult.NotDone, await f.Service.LinkContentAsync(request.Id, content.Id));
        Assert.Null((await f.Db.ContentRequests.AsNoTracking().SingleAsync()).LinkedContentId);
    }

    [Fact]
    public async Task Link_IsRefused_ForDraftArchivedOrMissingContent_AndForAnUnknownRequest()
    {
        await using var f = await CreateAsync();
        var draft = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "draft", "پیش‌نویس", ContentFormat.Article, T0, ContentStatus.Draft);
        var archived = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "arc", "بایگانی", ContentFormat.Article, T0, ContentStatus.Archived);
        var request = await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف", ContentRequestStatus.Done);

        Assert.Equal(ContentRequestLinkResult.ContentNotFound, await f.Service.LinkContentAsync(request.Id, draft.Id));
        Assert.Equal(ContentRequestLinkResult.ContentNotFound, await f.Service.LinkContentAsync(request.Id, archived.Id));
        Assert.Equal(ContentRequestLinkResult.ContentNotFound, await f.Service.LinkContentAsync(request.Id, 9999));
        Assert.Equal(ContentRequestLinkResult.NotFound, await f.Service.LinkContentAsync(9999, draft.Id));
        Assert.Null((await f.Db.ContentRequests.AsNoTracking().SingleAsync()).LinkedContentId);
    }

    [Fact]
    public async Task LeavingDone_RemovesTheLinkedContent()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "made", "محتوا", ContentFormat.Article, T0);
        var request = await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف", ContentRequestStatus.Done, linkedContentId: content.Id);

        await f.Service.UpdateAsync(request.Id, ContentRequestStatus.InProgress, null);

        Assert.Null((await f.Db.ContentRequests.AsNoTracking().SingleAsync()).LinkedContentId);
    }

    [Fact]
    public async Task Unlink_RemovesTheLink_AndReportsUnknownRequests()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "made", "محتوا", ContentFormat.Article, T0);
        var request = await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف", ContentRequestStatus.Done, linkedContentId: content.Id);

        Assert.True(await f.Service.UnlinkContentAsync(request.Id));
        Assert.Null((await f.Db.ContentRequests.AsNoTracking().SingleAsync()).LinkedContentId);
        Assert.False(await f.Service.UnlinkContentAsync(9999));
    }

    [Fact]
    public async Task SearchPublishedContent_FindsOnlyPublished_WithNormalizedText_AndRespectsTake()
    {
        await using var f = await CreateAsync();
        await BrowseTestData.AddContentAsync(f.Db, f.Creator, "a", "کتاب اقتصاد", ContentFormat.Article, T0.AddMinutes(1));
        await BrowseTestData.AddContentAsync(f.Db, f.Creator, "b", "کتاب تاریخ", ContentFormat.Article, T0.AddMinutes(2));
        await BrowseTestData.AddContentAsync(f.Db, f.Creator, "c", "کتاب پیش‌نویس", ContentFormat.Article, T0.AddMinutes(3), ContentStatus.Draft);
        await BrowseTestData.AddContentAsync(f.Db, f.Creator, "d", "فیلم", ContentFormat.Article, T0.AddMinutes(4));

        // «ك» عربی و «کتاب» فارسی یکسان‌اند (بخش ۳.۷)؛ پیش‌نویس هرگز؛ جدیدتر اول
        var found = await f.Service.SearchPublishedContentAsync("كتاب", 8);
        Assert.Equal(new[] { "b", "a" }, found.Select(c => c.Slug).ToArray());

        Assert.Single(await f.Service.SearchPublishedContentAsync("کتاب", 1));
        Assert.Empty(await f.Service.SearchPublishedContentAsync("   ", 8));
        Assert.Empty(await f.Service.SearchPublishedContentAsync(null, 8));
        Assert.Empty(await f.Service.SearchPublishedContentAsync("کتاب", 0));
    }
}
