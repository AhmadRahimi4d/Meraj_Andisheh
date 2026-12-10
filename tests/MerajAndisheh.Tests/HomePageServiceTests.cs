using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Home;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۸: داده‌ی صفحه‌ی اصلی: اسلایدها و قفسه‌ها با قواعد رده‌ی سنی و «برترین‌های هفته».</summary>
public class HomePageServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required HomePageService Service { get; init; }
        public required Dictionary<string, AgeGroupOption> Ages { get; init; }
        public required int Creator { get; init; }

        public async Task<HomePageView> HomeAsync(AgeGroupOption age)
            => await Service.GetAsync(age, await BrowseTestData.LoadTreeAsync(Db));

        public async Task<HomeShelf> AddShelfAsync(string title, HomeShelfType type, bool visible = true, int? topicId = null, int? order = null)
        {
            var last = await Db.HomeShelves.MaxAsync(s => (int?)s.SortOrder) ?? 0;
            var shelf = new HomeShelf { Title = title, Type = type, IsVisible = visible, TopicId = topicId, SortOrder = order ?? last + 1 };
            Db.HomeShelves.Add(shelf);
            await Db.SaveChangesAsync();
            return shelf;
        }

        public async Task<HeroSlide> AddSlideAsync(string title, int order, bool active = true, int[]? ageGroupIds = null)
        {
            var slide = new HeroSlide
            {
                Title = title,
                ImageKey = "public/2026/12/" + Guid.NewGuid().ToString("N") + ".png",
                SortOrder = order,
                IsActive = active,
                AgeGroups = (ageGroupIds ?? []).Select(id => new HeroSlideAgeGroup { AgeGroupId = id }).ToList()
            };
            Db.HeroSlides.Add(slide);
            await Db.SaveChangesAsync();
            return slide;
        }

        public Task<ContentItem> AddContentAsync(string slug, DateTime publishedAt, ContentStatus status = ContentStatus.Published, int[]? topicIds = null, int[]? ageGroupIds = null)
            => BrowseTestData.AddContentAsync(Db, Creator, slug, "عنوان " + slug, ContentFormat.Article, publishedAt, status, topicIds: topicIds, ageGroupIds: ageGroupIds);

        public async Task AddViewsAsync(int contentId, int count, DateTime when, bool counted = true)
        {
            for (var i = 0; i < count; i++)
            {
                Db.ViewEvents.Add(new ViewEvent { ContentId = contentId, VisitorId = Guid.NewGuid(), OccurredAt = when, IsCounted = counted });
            }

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
        var ages = await BrowseTestData.LoadAgeGroupsAsync(db);

        return new Fixture
        {
            Database = database,
            Db = db,
            Service = new HomePageService(db, new FakeClock(Now)),
            Ages = ages,
            Creator = creator
        };
    }

    private static string[] Slugs(HomeShelfView shelf) => shelf.Items.Select(i => i.Slug).ToArray();

    // ------------------------------------------------------------------ اسلایدر

    [Fact]
    public async Task Slides_AreActiveOnly_InOrder_AndFilteredByAgeGroup()
    {
        await using var f = await CreateAsync();
        await f.AddSlideAsync("برای همه", 2);
        await f.AddSlideAsync("فقط کودک", 1, ageGroupIds: [f.Ages["child"].Id]);
        await f.AddSlideAsync("فقط نوجوان", 3, ageGroupIds: [f.Ages["teen"].Id]);
        await f.AddSlideAsync("غیرفعال", 4, active: false);

        Assert.Equal(new[] { "فقط کودک", "برای همه" }, (await f.HomeAsync(f.Ages["child"])).Slides.Select(s => s.Title).ToArray());
        Assert.Equal(new[] { "برای همه", "فقط نوجوان" }, (await f.HomeAsync(f.Ages["teen"])).Slides.Select(s => s.Title).ToArray());

        // رده‌ی نامرتبط (بزرگسال) و بیننده‌ی بدون رده فقط اسلاید همگانی را می‌بینند
        Assert.Equal(new[] { "برای همه" }, (await f.HomeAsync(f.Ages["adult"])).Slides.Select(s => s.Title).ToArray());
        Assert.Equal(new[] { "برای همه" }, (await f.HomeAsync(AgeGroupDefaults.Neutral)).Slides.Select(s => s.Title).ToArray());
    }

    [Fact]
    public async Task ASlideForSeveralAgeGroups_ShowsForEachOfThem_AndNoOneElse()
    {
        await using var f = await CreateAsync();
        await f.AddSlideAsync("کودک و نوجوان", 1, ageGroupIds: [f.Ages["child"].Id, f.Ages["teen"].Id]);
        await f.AddSlideAsync("همه", 2);

        Assert.Equal(new[] { "کودک و نوجوان", "همه" }, (await f.HomeAsync(f.Ages["child"])).Slides.Select(s => s.Title).ToArray());
        Assert.Equal(new[] { "کودک و نوجوان", "همه" }, (await f.HomeAsync(f.Ages["teen"])).Slides.Select(s => s.Title).ToArray());
        Assert.Equal(new[] { "همه" }, (await f.HomeAsync(f.Ages["youth"])).Slides.Select(s => s.Title).ToArray());
        Assert.Equal(new[] { "همه" }, (await f.HomeAsync(f.Ages["adult"])).Slides.Select(s => s.Title).ToArray());
    }

    [Fact]
    public async Task Slides_GetAPublicImageUrl_AndTheirLinkAndSubtitle()
    {
        await using var f = await CreateAsync();
        var slide = await f.AddSlideAsync("اسلاید", 1);
        slide.Subtitle = "زیرعنوان";
        slide.LinkUrl = "/content";
        slide.ImageKey = "public/2026/12/0123456789abcdef0123456789abcdef.png"; // کلید واقعی: GUID بدون خط تیره
        await f.Db.SaveChangesAsync();

        var view = Assert.Single((await f.HomeAsync(f.Ages["adult"])).Slides);

        Assert.Equal("/media/2026/12/0123456789abcdef0123456789abcdef.png", view.ImageUrl);
        Assert.Equal("زیرعنوان", view.Subtitle);
        Assert.Equal("/content", view.LinkUrl);
    }

    [Fact]
    public async Task ASlideWithAnInvalidImageKey_IsSkipped()
    {
        await using var f = await CreateAsync();
        var bad = await f.AddSlideAsync("بد", 1);
        bad.ImageKey = "not-public/x.png";
        await f.Db.SaveChangesAsync();
        await f.AddSlideAsync("خوب", 2);

        Assert.Equal(new[] { "خوب" }, (await f.HomeAsync(f.Ages["adult"])).Slides.Select(s => s.Title).ToArray());
    }

    // ------------------------------------------------------------------ قفسه‌ها: ترتیب و نمایان بودن

    [Fact]
    public async Task Shelves_FollowSortOrder_SkipHiddenOnes_AndOmitEmptyOnes()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync("a", Now.AddDays(-1));
        await f.AddShelfAsync("سوم", HomeShelfType.Latest, order: 3);
        await f.AddShelfAsync("اول", HomeShelfType.Latest, order: 1);
        await f.AddShelfAsync("پنهان", HomeShelfType.Latest, visible: false, order: 2);
        await f.AddShelfAsync("ویژه‌ی خالی", HomeShelfType.Featured, order: 4); // هیچ محتوای ویژه‌ای نیست

        var home = await f.HomeAsync(f.Ages["adult"]);

        Assert.Equal(new[] { "اول", "سوم" }, home.Shelves.Select(s => s.Title).ToArray());
    }

    [Fact]
    public async Task ReorderingAShelf_ChangesTheHomePageOrderImmediately()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync("a", Now.AddDays(-1));
        var first = await f.AddShelfAsync("الف", HomeShelfType.Latest);
        await f.AddShelfAsync("ب", HomeShelfType.Latest);
        var admin = new HomeShelfAdminService(f.Db, Microsoft.Extensions.Logging.Abstractions.NullLogger<HomeShelfAdminService>.Instance);

        Assert.Equal(new[] { "الف", "ب" }, (await f.HomeAsync(f.Ages["adult"])).Shelves.Select(s => s.Title).ToArray());

        await admin.MoveAsync(first.Id, 1);
        Assert.Equal(new[] { "ب", "الف" }, (await f.HomeAsync(f.Ages["adult"])).Shelves.Select(s => s.Title).ToArray());

        await admin.SetVisibleAsync(first.Id, false);
        Assert.Equal(new[] { "ب" }, (await f.HomeAsync(f.Ages["adult"])).Shelves.Select(s => s.Title).ToArray());
    }

    [Fact]
    public async Task ThePersonalizedShelf_StaysEmptyAndHidden_UntilStageTwenty()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync("a", Now.AddDays(-1));
        await f.AddShelfAsync("پیشنهادهای شما", HomeShelfType.Personalized);

        Assert.Empty((await f.HomeAsync(f.Ages["adult"])).Shelves);
    }

    // ------------------------------------------------------------------ تازه‌ترین‌ها و رده‌ی سنی (مثال A/B/C بخش ۳.۲)

    [Fact]
    public async Task Latest_FollowsTheAgeGroupExample_ForChildTeenAndAdult()
    {
        await using var f = await CreateAsync();
        // A: هدف نوجوان و جوان؛ B: هدف بزرگسال؛ C: بدون هدف. تاریخ: B جدیدتر از C و C جدیدتر از A
        await f.AddContentAsync("a", Now.AddDays(-3), ageGroupIds: [f.Ages["teen"].Id, f.Ages["youth"].Id]);
        await f.AddContentAsync("b", Now.AddDays(-1), ageGroupIds: [f.Ages["adult"].Id]);
        await f.AddContentAsync("c", Now.AddDays(-2));
        await f.AddShelfAsync("تازه‌ترین‌ها", HomeShelfType.Latest);

        Assert.Equal(new[] { "c" }, Slugs(Assert.Single((await f.HomeAsync(f.Ages["child"])).Shelves)));
        Assert.Equal(new[] { "a", "c", "b" }, Slugs(Assert.Single((await f.HomeAsync(f.Ages["teen"])).Shelves)));
        Assert.Equal(new[] { "b", "c", "a" }, Slugs(Assert.Single((await f.HomeAsync(f.Ages["adult"])).Shelves)));
    }

    [Fact]
    public async Task Shelves_NeverContainDraftOrArchivedContent()
    {
        await using var f = await CreateAsync();
        await f.AddContentAsync("published", Now.AddDays(-1));
        await f.AddContentAsync("draft", Now.AddDays(-1), ContentStatus.Draft);
        await f.AddContentAsync("archived", Now.AddDays(-1), ContentStatus.Archived);
        await f.AddShelfAsync("تازه‌ترین‌ها", HomeShelfType.Latest);

        Assert.Equal(new[] { "published" }, Slugs(Assert.Single((await f.HomeAsync(f.Ages["adult"])).Shelves)));
    }

    // ------------------------------------------------------------------ برترین‌های هفته

    [Fact]
    public async Task Trending_CountsOnlyCountedViewsOfTheLastSevenDays_MostViewedFirst()
    {
        await using var f = await CreateAsync();
        var popular = await f.AddContentAsync("popular", Now.AddDays(-30));
        var modest = await f.AddContentAsync("modest", Now.AddDays(-30));
        var old = await f.AddContentAsync("old", Now.AddDays(-30));
        var uncounted = await f.AddContentAsync("uncounted", Now.AddDays(-30));
        await f.AddShelfAsync("برترین‌های هفته", HomeShelfType.Trending);

        await f.AddViewsAsync(popular.Id, 3, Now.AddDays(-1));
        await f.AddViewsAsync(modest.Id, 1, Now.AddDays(-6));
        await f.AddViewsAsync(old.Id, 5, Now.AddDays(-8)); // ۸ روز پیش: نمی‌شمارد
        await f.AddViewsAsync(uncounted.Id, 4, Now.AddDays(-1), counted: false);

        var shelf = Assert.Single((await f.HomeAsync(f.Ages["adult"])).Shelves);

        Assert.Equal(new[] { "popular", "modest" }, Slugs(shelf));
    }

    [Fact]
    public async Task Trending_ABoundaryViewExactlySevenDaysAgoStillCounts()
    {
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync("edge", Now.AddDays(-30));
        await f.AddShelfAsync("برترین‌های هفته", HomeShelfType.Trending);
        await f.AddViewsAsync(content.Id, 1, HomeRules.TrendingSince(Now));

        Assert.Equal(new[] { "edge" }, Slugs(Assert.Single((await f.HomeAsync(f.Ages["adult"])).Shelves)));
    }

    [Fact]
    public async Task Trending_RespectsTheChildFilter_AndSkipsUnpublishedContent()
    {
        await using var f = await CreateAsync();
        var adultOnly = await f.AddContentAsync("adult-only", Now.AddDays(-30), ageGroupIds: [f.Ages["adult"].Id]);
        var open = await f.AddContentAsync("open", Now.AddDays(-30));
        var draft = await f.AddContentAsync("draft", Now.AddDays(-30), ContentStatus.Draft);
        await f.AddShelfAsync("برترین‌های هفته", HomeShelfType.Trending);

        await f.AddViewsAsync(adultOnly.Id, 9, Now.AddDays(-1));
        await f.AddViewsAsync(draft.Id, 9, Now.AddDays(-1));
        await f.AddViewsAsync(open.Id, 1, Now.AddDays(-1));

        Assert.Equal(new[] { "open" }, Slugs(Assert.Single((await f.HomeAsync(f.Ages["child"])).Shelves)));
        Assert.Equal(new[] { "adult-only", "open" }, Slugs(Assert.Single((await f.HomeAsync(f.Ages["adult"])).Shelves)));
    }

    [Fact]
    public async Task Trending_IsHiddenWhenNothingWasViewedThisWeek()
    {
        await using var f = await CreateAsync();
        var content = await f.AddContentAsync("quiet", Now.AddDays(-30));
        await f.AddShelfAsync("برترین‌های هفته", HomeShelfType.Trending);
        await f.AddViewsAsync(content.Id, 5, Now.AddDays(-20));

        Assert.Empty((await f.HomeAsync(f.Ages["adult"])).Shelves);
    }

    // ------------------------------------------------------------------ ویژه و موضوعی

    [Fact]
    public async Task Featured_ShowsOnlyFeaturedContent()
    {
        await using var f = await CreateAsync();
        var featured = await f.AddContentAsync("featured", Now.AddDays(-2));
        await f.AddContentAsync("plain", Now.AddDays(-1));
        featured.IsFeatured = true;
        await f.Db.SaveChangesAsync();
        await f.AddShelfAsync("ویژه", HomeShelfType.Featured);

        Assert.Equal(new[] { "featured" }, Slugs(Assert.Single((await f.HomeAsync(f.Ages["adult"])).Shelves)));
    }

    [Fact]
    public async Task ByTopic_IncludesSubtopicContent_AndExcludesOtherTopics()
    {
        await using var f = await CreateAsync();
        var history = await BrowseTestData.AddTopicAsync(f.Db, "تاریخ");
        var modern = await BrowseTestData.AddTopicAsync(f.Db, "ایران معاصر", history.Id);
        var media = await BrowseTestData.AddTopicAsync(f.Db, "رسانه");

        await f.AddContentAsync("history-root", Now.AddDays(-3), topicIds: [history.Id]);
        await f.AddContentAsync("history-child", Now.AddDays(-2), topicIds: [modern.Id]);
        await f.AddContentAsync("media", Now.AddDays(-1), topicIds: [media.Id]);
        await f.AddShelfAsync("تاریخ", HomeShelfType.ByTopic, topicId: history.Id);

        var shelf = Assert.Single((await f.HomeAsync(f.Ages["adult"])).Shelves);

        Assert.Equal(new[] { "history-child", "history-root" }, Slugs(shelf));
        Assert.Equal(history.Id, shelf.TopicId);
    }

    [Fact]
    public async Task ByTopic_IsOmitted_ForAnInactiveOrMissingTopic()
    {
        await using var f = await CreateAsync();
        var inactive = await BrowseTestData.AddTopicAsync(f.Db, "غیرفعال", isActive: false);
        await f.AddContentAsync("a", Now.AddDays(-1), topicIds: [inactive.Id]);
        await f.AddShelfAsync("غیرفعال", HomeShelfType.ByTopic, topicId: inactive.Id);
        await f.AddShelfAsync("بدون موضوع", HomeShelfType.ByTopic, topicId: null);

        Assert.Empty((await f.HomeAsync(f.Ages["adult"])).Shelves);
    }

    // ------------------------------------------------------------------ تعداد مورد

    [Fact]
    public async Task ItemsPerShelf_DefaultsToTwelve_AndFollowsTheSetting()
    {
        await using var f = await CreateAsync();
        for (var i = 1; i <= 15; i++) await f.AddContentAsync("c" + i, Now.AddHours(-i));
        await f.AddShelfAsync("تازه‌ترین‌ها", HomeShelfType.Latest);

        Assert.Equal(12, Assert.Single((await f.HomeAsync(f.Ages["adult"])).Shelves).Items.Count);

        f.Db.SiteSettings.Add(new SiteSetting { Key = SiteSettingKeys.HomeItemsPerShelf, Value = "3" });
        await f.Db.SaveChangesAsync();

        Assert.Equal(new[] { "c1", "c2", "c3" }, Slugs(Assert.Single((await f.HomeAsync(f.Ages["adult"])).Shelves)));
    }
}
