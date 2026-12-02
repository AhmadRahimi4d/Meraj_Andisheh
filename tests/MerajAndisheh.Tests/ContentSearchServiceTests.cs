using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۲: جستجو و فیلتر بانک محتوا روی دیتابیس (بخش‌های ۳.۲، ۳.۷ و ۳.۸).</summary>
public class ContentSearchServiceTests
{
    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required ContentSearchService Service { get; init; }
        public required Dictionary<string, AgeGroupOption> Ages { get; init; }
        public int CreatorId { get; init; }

        public AgeGroupOption Adult => Ages["adult"];

        public async Task<TopicTree> TreeAsync() => await BrowseTestData.LoadTreeAsync(Db);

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

        return new Fixture
        {
            Database = database,
            Db = db,
            Service = new ContentSearchService(db),
            Ages = await BrowseTestData.LoadAgeGroupsAsync(db),
            CreatorId = creatorId
        };
    }

    private static string Slugs(PagedResult<ContentCardRow> result) => string.Join(",", result.Items.Select(i => i.Slug));

    private static DateTime Day(int month) => new(2026, month, 1, 0, 0, 0, DateTimeKind.Utc);

    private static ContentSearchCriteria Criteria(
        string q = "", int[]? topics = null, int[]? tags = null, int[]? people = null,
        ContentFormat[]? formats = null, int[]? impacts = null, int[]? ages = null,
        ContentSortOrder sort = ContentSortOrder.Newest, int page = 1)
        => new(q, topics ?? [], tags ?? [], people ?? [], formats ?? [], impacts ?? [], ages ?? [], sort, page);

    // تاریخ (ریشه) ← ایران معاصر؛ رسانه؛ اقتصاد — و چند محتوا (بخش ۳.۸)
    private static async Task<(int History, int Contemporary, int Media, int Economy)> SeedSpecExampleAsync(Fixture f)
    {
        var history = await BrowseTestData.AddTopicAsync(f.Db, "تاریخ");
        var contemporary = await BrowseTestData.AddTopicAsync(f.Db, "ایران معاصر", history.Id);
        var media = await BrowseTestData.AddTopicAsync(f.Db, "رسانه", sortOrder: 2);
        var economy = await BrowseTestData.AddTopicAsync(f.Db, "اقتصاد", sortOrder: 3);

        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "v1", "ویدیوی اول", ContentFormat.Video, Day(1), topicIds: [contemporary.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "v2", "ویدیوی دوم", ContentFormat.Video, Day(2), topicIds: [media.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "v3", "ویدیوی سوم", ContentFormat.Video, Day(3), topicIds: [economy.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "a1", "مقاله‌ی تاریخ", ContentFormat.Article, Day(4), topicIds: [history.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "draft", "پیش‌نویس", ContentFormat.Video, Day(5), status: ContentStatus.Draft, topicIds: [history.Id]);

        return (history.Id, contemporary.Id, media.Id, economy.Id);
    }

    [Fact]
    public async Task OnlyPublishedContent_IsReturned()
    {
        await using var f = await CreateAsync();
        await SeedSpecExampleAsync(f);

        var result = await f.Service.SearchAsync(Criteria(), f.Adult, await f.TreeAsync());

        Assert.Equal(4, result.TotalCount);
        Assert.DoesNotContain("draft", Slugs(result));
    }

    [Fact]
    public async Task SpecExample_TopicsHistoryOrMedia_AndFormatVideo()
    {
        // مثال ۳.۸: موضوع {تاریخ، رسانه} و قالب {ویدیو} ← ویدیوهای «تاریخ» (یا زیرموضوعش) یا «رسانه»
        await using var f = await CreateAsync();
        var (history, _, media, _) = await SeedSpecExampleAsync(f);

        var result = await f.Service.SearchAsync(
            Criteria(topics: [history, media], formats: [ContentFormat.Video]), f.Adult, await f.TreeAsync());

        Assert.Equal("v2,v1", Slugs(result));
    }

    [Fact]
    public async Task SelectingAParentTopic_AlsoReturnsChildTopicContent()
    {
        await using var f = await CreateAsync();
        var (history, _, _, _) = await SeedSpecExampleAsync(f);

        var result = await f.Service.SearchAsync(Criteria(topics: [history]), f.Adult, await f.TreeAsync());

        Assert.Equal("a1,v1", Slugs(result));
    }

    [Fact]
    public async Task SelectingAChildTopic_DoesNotReturnParentContent()
    {
        await using var f = await CreateAsync();
        var (_, contemporary, _, _) = await SeedSpecExampleAsync(f);

        var result = await f.Service.SearchAsync(Criteria(topics: [contemporary]), f.Adult, await f.TreeAsync());

        Assert.Equal("v1", Slugs(result));
    }

    [Fact]
    public async Task ArabicAndPersianLetters_GiveTheSameResult()
    {
        await using var f = await CreateAsync();
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "book", "كتاب تازه", ContentFormat.Book, Day(1));
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "other", "چیز دیگر", ContentFormat.Article, Day(2));
        var tree = await f.TreeAsync();

        var arabic = await f.Service.SearchAsync(Criteria(q: "كتاب"), f.Adult, tree);
        var persian = await f.Service.SearchAsync(Criteria(q: "کتاب"), f.Adult, tree);

        Assert.Equal("book", Slugs(arabic));
        Assert.Equal(Slugs(arabic), Slugs(persian));
    }

    [Theory]
    [InlineData("میشود")]
    [InlineData("می شود")]
    [InlineData("می‌شود")]
    public async Task HalfSpaceVariants_FindTheSameContent(string query)
    {
        await using var f = await CreateAsync();
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "verb", "این کار می‌شود", ContentFormat.Article, Day(1));
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "other", "چیز دیگر", ContentFormat.Article, Day(2));

        var result = await f.Service.SearchAsync(Criteria(q: query), f.Adult, await f.TreeAsync());

        Assert.Equal("verb", Slugs(result));
    }

    [Fact]
    public async Task EveryWordOfTheQuery_MustMatch()
    {
        await using var f = await CreateAsync();
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "book", "كتاب تازه", ContentFormat.Book, Day(1));
        var tree = await f.TreeAsync();

        Assert.Equal(1, (await f.Service.SearchAsync(Criteria(q: "کتاب تازه"), f.Adult, tree)).TotalCount);
        Assert.Equal(0, (await f.Service.SearchAsync(Criteria(q: "کتاب نامعلوم"), f.Adult, tree)).TotalCount);
    }

    [Fact]
    public async Task Child_NeverSeesContentWithoutChildTarget_InSearchOrFilters()
    {
        await using var f = await CreateAsync();
        var child = f.Ages["child"];
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "for-teen", "ویژه‌ی نوجوان", ContentFormat.Article, Day(1), ageGroupIds: [f.Ages["teen"].Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "for-all", "ویژه‌ی همه", ContentFormat.Article, Day(2));
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "for-child", "ویژه‌ی کودک", ContentFormat.Article, Day(3), ageGroupIds: [child.Id]);
        var tree = await f.TreeAsync();

        var all = await f.Service.SearchAsync(Criteria(), child, tree);
        var byText = await f.Service.SearchAsync(Criteria(q: "ویژه"), child, tree);
        // حتی اگر نشانی دست‌کاری شود و فیلتر رده‌ی نوجوان بخواهد، فیلتر سخت کودک برنده است
        var tamperedAgeFilter = await f.Service.SearchAsync(Criteria(ages: [f.Ages["teen"].Id]), child, tree);

        Assert.Equal("for-child,for-all", Slugs(all));
        Assert.Equal("for-child,for-all", Slugs(byText));
        Assert.Equal("for-child,for-all", Slugs(tamperedAgeFilter));
    }

    [Fact]
    public async Task AgeFilter_ShowsExplicitTargetAndUntargetedContent_ButNotOtherGroups()
    {
        await using var f = await CreateAsync();
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "a", "الف", ContentFormat.Article, Day(1), ageGroupIds: [f.Ages["teen"].Id, f.Ages["youth"].Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "b", "ب", ContentFormat.Article, Day(3), ageGroupIds: [f.Adult.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "c", "ج", ContentFormat.Article, Day(2));

        var result = await f.Service.SearchAsync(Criteria(ages: [f.Ages["teen"].Id]), f.Adult, await f.TreeAsync());

        Assert.Equal("c,a", Slugs(result));
    }

    [Fact]
    public async Task DefaultSort_UsesTheThreeGroupAgeOrder()
    {
        // مثال A/B/C بخش ۳.۲ از مسیر کامل سرویس
        await using var f = await CreateAsync();
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "A", "الف", ContentFormat.Article, Day(1), ageGroupIds: [f.Ages["teen"].Id, f.Ages["youth"].Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "B", "ب", ContentFormat.Article, Day(3), ageGroupIds: [f.Adult.Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "C", "ج", ContentFormat.Article, Day(2));
        var tree = await f.TreeAsync();

        Assert.Equal("B,C,A", Slugs(await f.Service.SearchAsync(Criteria(), f.Adult, tree)));
        Assert.Equal("A,C,B", Slugs(await f.Service.SearchAsync(Criteria(), f.Ages["teen"], tree)));
        Assert.Equal("C", Slugs(await f.Service.SearchAsync(Criteria(), f.Ages["child"], tree)));
    }

    [Fact]
    public async Task MostViewedAndMostLiked_SortByCounters_WithNewestAsTieBreaker()
    {
        await using var f = await CreateAsync();
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "low", "کم", ContentFormat.Article, Day(1), views: 5, likes: 90);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "high", "زیاد", ContentFormat.Article, Day(2), views: 500, likes: 10);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "tie", "مساوی", ContentFormat.Article, Day(3), views: 5, likes: 10);
        var tree = await f.TreeAsync();

        var byViews = await f.Service.SearchAsync(Criteria(sort: ContentSortOrder.MostViewed), f.Adult, tree);
        var byLikes = await f.Service.SearchAsync(Criteria(sort: ContentSortOrder.MostLiked), f.Adult, tree);

        Assert.Equal("high,tie,low", Slugs(byViews));
        Assert.Equal("low,tie,high", Slugs(byLikes));
    }

    [Fact]
    public async Task Paging_Uses12PerPage_AndAnOutOfRangePageGoesToTheLastPage()
    {
        await using var f = await CreateAsync();
        for (var i = 1; i <= 30; i++)
        {
            await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, $"c{i:D2}", $"محتوای {i}", ContentFormat.Article, Day(1).AddDays(i));
        }
        var tree = await f.TreeAsync();

        var first = await f.Service.SearchAsync(Criteria(page: 1), f.Adult, tree);
        var third = await f.Service.SearchAsync(Criteria(page: 3), f.Adult, tree);
        var beyond = await f.Service.SearchAsync(Criteria(page: 99), f.Adult, tree);

        Assert.Equal(12, first.Items.Count);
        Assert.Equal(3, first.TotalPages);
        Assert.Equal(6, third.Items.Count);
        Assert.Equal(3, beyond.Page);
        Assert.Equal(6, beyond.Items.Count);
    }

    [Fact]
    public async Task TagsPeopleAndImpact_AreOrWithinAGroup_AndAndBetweenGroups()
    {
        await using var f = await CreateAsync();
        var tagA = await BrowseTestData.AddTagAsync(f.Db, "برچسب الف");
        var tagB = await BrowseTestData.AddTagAsync(f.Db, "برچسب ب");
        var person = await BrowseTestData.AddPersonAsync(f.Db, "شخصیت نمونه");
        var low = await BrowseTestData.AddImpactAsync(f.Db, "کم", 1);
        var high = await BrowseTestData.AddImpactAsync(f.Db, "زیاد", 3);

        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "x1", "ایکس یک", ContentFormat.Article, Day(1), tagIds: [tagA.Id], impactId: low.Id);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "x2", "ایکس دو", ContentFormat.Article, Day(2), tagIds: [tagB.Id], personIds: [person.Id], impactId: high.Id);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "x3", "ایکس سه", ContentFormat.Article, Day(3));
        var tree = await f.TreeAsync();

        var tags = await f.Service.SearchAsync(Criteria(tags: [tagA.Id, tagB.Id]), f.Adult, tree);
        var tagAndImpact = await f.Service.SearchAsync(Criteria(tags: [tagA.Id, tagB.Id], impacts: [high.Id]), f.Adult, tree);
        var byPerson = await f.Service.SearchAsync(Criteria(people: [person.Id]), f.Adult, tree);

        Assert.Equal("x2,x1", Slugs(tags));
        Assert.Equal("x2", Slugs(tagAndImpact));
        Assert.Equal("x2", Slugs(byPerson));
    }

    [Fact]
    public async Task FilterOptions_ListTagsPeopleAndImpactLevels()
    {
        await using var f = await CreateAsync();
        await BrowseTestData.AddTagAsync(f.Db, "برچسب");
        await BrowseTestData.AddPersonAsync(f.Db, "شخصیت");
        await BrowseTestData.AddImpactAsync(f.Db, "زیاد", 3);
        await BrowseTestData.AddImpactAsync(f.Db, "کم", 1);

        var options = await f.Service.GetFilterOptionsAsync();

        Assert.Single(options.Tags);
        Assert.Single(options.People);
        Assert.Equal(new[] { "کم", "زیاد" }, options.ImpactLevels.Select(i => i.Name).ToArray());
    }

    [Fact]
    public async Task Suggest_NeedsTwoCharacters()
    {
        await using var f = await CreateAsync();
        await SeedSpecExampleAsync(f);

        var one = await f.Service.SuggestAsync("ا", f.Adult, await f.TreeAsync());

        Assert.Empty(one);
    }

    [Fact]
    public async Task Suggest_ReturnsTopicPersonAndContent_AtMostEight()
    {
        await using var f = await CreateAsync();
        await BrowseTestData.AddTopicAsync(f.Db, "تاریخ معاصر");
        await BrowseTestData.AddTopicAsync(f.Db, "تاریخ هنر", sortOrder: 2);
        await BrowseTestData.AddTopicAsync(f.Db, "تاریخ رسانه", sortOrder: 3);
        await BrowseTestData.AddPersonAsync(f.Db, "مورخ تاریخ‌نگار");
        for (var i = 1; i <= 20; i++)
        {
            await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, $"h{i:D2}", $"تاریخ شماره {i}", ContentFormat.Article, Day(1).AddDays(i));
        }

        var result = await f.Service.SuggestAsync("تاریخ", f.Adult, await f.TreeAsync());

        Assert.Equal(SuggestionRules.MaxItems, result.Count);
        Assert.Equal(2, result.Count(s => s.Kind == SuggestionKind.Topic));
        Assert.Equal(1, result.Count(s => s.Kind == SuggestionKind.Person));
        Assert.Equal(5, result.Count(s => s.Kind == SuggestionKind.Content));
    }

    [Fact]
    public async Task Suggest_HidesContentTheChildMayNotSee_AndDrafts()
    {
        await using var f = await CreateAsync();
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "teen-only", "راز بزرگ‌ترها", ContentFormat.Article, Day(1), ageGroupIds: [f.Ages["teen"].Id]);
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "for-all", "راز همه", ContentFormat.Article, Day(2));
        await BrowseTestData.AddContentAsync(f.Db, f.CreatorId, "draft", "راز پنهان", ContentFormat.Article, Day(3), status: ContentStatus.Draft);

        var result = await f.Service.SuggestAsync("راز", f.Ages["child"], await f.TreeAsync());

        Assert.Equal(new[] { "for-all" }, result.Where(s => s.Kind == SuggestionKind.Content).Select(s => s.Key).ToArray());
    }
}
