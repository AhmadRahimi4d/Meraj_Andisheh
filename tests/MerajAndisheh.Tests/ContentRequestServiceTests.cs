using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.ContentRequests;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۷: ثبت و پیگیری درخواست محتوا توسط کاربر (بخش ۳.۱۳ و معیارهای مرحله).</summary>
public class ContentRequestServiceTests
{
    private static readonly DateTime T0 = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required FakeClock Clock { get; init; }
        public required ContentRequestService Service { get; init; }
        public required Dictionary<string, AgeGroupOption> Ages { get; init; }
        public required int Member { get; init; }
        public required int Other { get; init; }
        public required int Creator { get; init; }

        public Task<ContentRequestSubmitResult> SubmitAsync(int userId, string title = "عنوان", string description = "توضیح", string? link = null)
            => Service.SubmitAsync(userId, title, description, link);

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
        var clock = new FakeClock(T0);

        return new Fixture
        {
            Database = database,
            Db = db,
            Clock = clock,
            Service = new ContentRequestService(db, clock),
            Ages = ages,
            Creator = creator,
            Member = await CommentTestData.AddUserAsync(db, "member", ages["adult"].Id),
            Other = await CommentTestData.AddUserAsync(db, "other", ages["adult"].Id)
        };
    }

    [Fact]
    public async Task Submit_CreatesASubmittedRequest_WithCleanedFieldsAndClockTimes()
    {
        await using var f = await CreateAsync();

        var result = await f.SubmitAsync(f.Member, "  مسیر   اقتصاد \n ایران ", "  توضیح کامل \n دو خطی ", " HTTPS://example.com/a ");

        Assert.Equal(ContentRequestSubmitStatus.Created, result.Status);

        var saved = await f.Db.ContentRequests.AsNoTracking().SingleAsync();
        Assert.Equal(result.RequestId, saved.Id);
        Assert.Equal(f.Member, saved.UserId);
        Assert.Equal("مسیر اقتصاد ایران", saved.Title);
        Assert.Equal("توضیح کامل \n دو خطی", saved.Description);
        Assert.Equal("https://example.com/a", saved.Link);
        Assert.Equal(ContentRequestStatus.Submitted, saved.Status);
        Assert.Null(saved.AdminNote);
        Assert.Null(saved.LinkedContentId);
        Assert.Equal(T0, saved.CreatedAt);
        Assert.Equal(T0, saved.UpdatedAt);
    }

    [Fact]
    public async Task Submit_WithoutLink_StoresNull()
    {
        await using var f = await CreateAsync();

        await f.SubmitAsync(f.Member, link: "   ");

        Assert.Null((await f.Db.ContentRequests.AsNoTracking().SingleAsync()).Link);
    }

    [Fact]
    public async Task SpecExample_TheFourthOpenRequestIsRejected_AndAllowedAfterOneIsDone()
    {
        await using var f = await CreateAsync();

        for (var i = 1; i <= 3; i++)
        {
            Assert.Equal(ContentRequestSubmitStatus.Created, (await f.SubmitAsync(f.Member, "درخواست " + i)).Status);
        }

        var fourth = await f.SubmitAsync(f.Member, "درخواست ۴");
        Assert.Equal(ContentRequestSubmitStatus.LimitReached, fourth.Status);
        Assert.Equal(3, await f.Db.ContentRequests.CountAsync());
        Assert.Equal(3, await f.Service.CountOpenAsync(f.Member));

        // یکی «انجام‌شده» شد ← ثبت ممکن می‌شود
        var first = await f.Db.ContentRequests.OrderBy(r => r.Id).FirstAsync();
        await f.Db.ContentRequests.Where(r => r.Id == first.Id).ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ContentRequestStatus.Done));

        Assert.Equal(2, await f.Service.CountOpenAsync(f.Member));
        Assert.Equal(ContentRequestSubmitStatus.Created, (await f.SubmitAsync(f.Member, "درخواست ۴")).Status);
        Assert.Equal(ContentRequestSubmitStatus.LimitReached, (await f.SubmitAsync(f.Member, "درخواست ۵")).Status);
    }

    [Fact]
    public async Task RejectedRequests_DoNotCountAsOpen_AndInProgressDoes()
    {
        await using var f = await CreateAsync();
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف", ContentRequestStatus.Rejected);
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "ب", ContentRequestStatus.Done);
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "ج", ContentRequestStatus.InProgress);

        Assert.Equal(1, await f.Service.CountOpenAsync(f.Member));
    }

    [Fact]
    public async Task TheLimitIsPerUser()
    {
        await using var f = await CreateAsync();
        for (var i = 1; i <= 3; i++) await f.SubmitAsync(f.Member, "م " + i);

        Assert.Equal(ContentRequestSubmitStatus.LimitReached, (await f.SubmitAsync(f.Member, "م ۴")).Status);
        Assert.Equal(ContentRequestSubmitStatus.Created, (await f.SubmitAsync(f.Other, "دیگری")).Status);
    }

    [Theory]
    [InlineData("", "توضیح", null, ContentRequestSubmitStatus.TitleEmpty)]
    [InlineData("عنوان", "  ", null, ContentRequestSubmitStatus.DescriptionEmpty)]
    [InlineData("عنوان", "توضیح", "ftp://example.com", ContentRequestSubmitStatus.LinkInvalid)]
    public async Task InvalidInput_IsRejected_AndNothingIsSaved(string title, string description, string? link, ContentRequestSubmitStatus expected)
    {
        await using var f = await CreateAsync();

        var result = await f.Service.SubmitAsync(f.Member, title, description, link);

        Assert.Equal(expected, result.Status);
        Assert.Null(result.RequestId);
        Assert.Empty(await f.Db.ContentRequests.ToListAsync());
    }

    [Fact]
    public async Task TooLongFields_AreRejected()
    {
        await using var f = await CreateAsync();

        Assert.Equal(ContentRequestSubmitStatus.TitleTooLong, (await f.Service.SubmitAsync(f.Member, new string('ا', 151), "توضیح", null)).Status);
        Assert.Equal(ContentRequestSubmitStatus.DescriptionTooLong, (await f.Service.SubmitAsync(f.Member, "عنوان", new string('ب', 2001), null)).Status);
        Assert.Empty(await f.Db.ContentRequests.ToListAsync());
    }

    [Fact]
    public async Task UnknownUser_CannotSubmit()
    {
        await using var f = await CreateAsync();

        Assert.Equal(ContentRequestSubmitStatus.UserNotFound, (await f.Service.SubmitAsync(9999, "عنوان", "توضیح", null)).Status);
        Assert.Empty(await f.Db.ContentRequests.ToListAsync());
    }

    [Fact]
    public async Task GetMine_ReturnsOnlyTheUsersOwnRequests_NewestFirst()
    {
        await using var f = await CreateAsync();
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "قدیمی", createdAt: T0);
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "جدید", createdAt: T0.AddDays(1));
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Other, "درخواست دیگری", createdAt: T0.AddDays(2));
        await ContentRequestTestData.AddRequestAsync(f.Db, null, "بی‌صاحب", createdAt: T0.AddDays(3));

        var mine = await f.Service.GetMineAsync(f.Member, f.Ages["adult"]);

        Assert.Equal(new[] { "جدید", "قدیمی" }, mine.Select(r => r.Title).ToArray());
        Assert.Equal(new[] { "درخواست دیگری" }, (await f.Service.GetMineAsync(f.Other, f.Ages["adult"])).Select(r => r.Title).ToArray());
    }

    [Fact]
    public async Task GetMine_ShowsTheNoteAndStatus_ToTheUser()
    {
        await using var f = await CreateAsync();
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "رد شد", ContentRequestStatus.Rejected, note: "خارج از دامنه‌ی استودیو است");

        var row = Assert.Single(await f.Service.GetMineAsync(f.Member, f.Ages["adult"]));

        Assert.Equal(ContentRequestStatus.Rejected, row.Status);
        Assert.Equal("خارج از دامنه‌ی استودیو است", row.ResponseNote);
        Assert.Null(row.LinkedTitle);
        Assert.Null(row.LinkedSlug);
    }

    [Fact]
    public async Task LinkedContent_GetsALinkOnlyWhenPublishedAndAllowedForTheViewersAge()
    {
        await using var f = await CreateAsync();

        var open = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "open", "محتوای عمومی", ContentFormat.Article, T0);
        var adultOnly = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "adult-only", "محتوای بزرگسال", ContentFormat.Article, T0,
            ageGroupIds: [f.Ages["adult"].Id]);
        var archived = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "archived", "محتوای بایگانی", ContentFormat.Article, T0, ContentStatus.Archived);

        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "الف", ContentRequestStatus.Done, linkedContentId: open.Id, createdAt: T0.AddMinutes(1));
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "ب", ContentRequestStatus.Done, linkedContentId: adultOnly.Id, createdAt: T0.AddMinutes(2));
        await ContentRequestTestData.AddRequestAsync(f.Db, f.Member, "ج", ContentRequestStatus.Done, linkedContentId: archived.Id, createdAt: T0.AddMinutes(3));

        var asAdult = (await f.Service.GetMineAsync(f.Member, f.Ages["adult"])).ToDictionary(r => r.Title);
        Assert.Equal("open", asAdult["الف"].LinkedSlug);
        Assert.Equal("adult-only", asAdult["ب"].LinkedSlug);
        Assert.Equal("محتوای بایگانی", asAdult["ج"].LinkedTitle);
        Assert.Null(asAdult["ج"].LinkedSlug); // بایگانی‌شده: فقط عنوان

        // دیدِ کودک: محتوای فقط بزرگسال لینک ندارد (فقط عنوان)
        var asChild = (await f.Service.GetMineAsync(f.Member, f.Ages["child"])).ToDictionary(r => r.Title);
        Assert.Equal("open", asChild["الف"].LinkedSlug);
        Assert.Equal("محتوای بزرگسال", asChild["ب"].LinkedTitle);
        Assert.Null(asChild["ب"].LinkedSlug);
    }
}
