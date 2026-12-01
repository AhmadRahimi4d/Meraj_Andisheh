using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.SmartImport;
using MerajAndisheh.Infrastructure.Taxonomy;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>
/// ورود هوشمند روی دیتابیس (مرحله‌ی ۱۰): تطبیق با سایت، «پیشنهاد ساخت» بدون ساخت خودکار،
/// و ساخت پیش‌نویس (همیشه پیش‌نویس) با ساخت اختیاری موردهای تازه.
/// </summary>
public class SmartImportServiceTests
{
    private const int Actor = 1;

    private sealed record Fixture(ContentTestHarness Harness, SqliteTestDatabase Database, SmartImportService Service) : IDisposable
    {
        public void Dispose()
        {
            Harness.Dispose();
            Database.Dispose();
        }
    }

    private static async Task<Fixture> StartAsync()
    {
        var database = new SqliteTestDatabase();
        var harness = new ContentTestHarness(database.CreateContext());
        await harness.SeedAsync();

        var db = harness.Db;
        var service = new SmartImportService(
            db,
            harness.Service,
            new TopicAdminService(db, NullLogger<TopicAdminService>.Instance),
            new TagAdminService(db, NullLogger<TagAdminService>.Instance),
            new PersonAdminService(db, harness.Uploads, harness.Storage, NullLogger<PersonAdminService>.Instance),
            NullLogger<SmartImportService>.Instance);

        return new Fixture(harness, database, service);
    }

    private static SmartImportData Data(
        string title = "عنوان ورودی",
        string[][]? topics = null,
        string[]? tags = null,
        string[]? people = null,
        string[]? ageGroups = null,
        string? impact = null)
        => new(
            title,
            "خلاصه‌ی ورودی",
            ContentFormat.Article,
            (topics ?? []).Select(t => (IReadOnlyList<string>)t).ToList(),
            tags ?? [],
            people ?? [],
            ageGroups ?? [],
            impact,
            15,
            [new SmartImportSourceLine("منبع ورودی", "https://example.org/s", "توضیح")],
            "<p>متن ورودی</p>");

    private static int Count<T>(IEnumerable<T> items) => items.Count();

    // ------------------------------------------------------------ متن آماده

    [Fact]
    public async Task PromptData_ListsTheCurrentNamesOfTheSite()
    {
        using var f = await StartAsync();
        f.Harness.Db.Topics.Add(new Topic { Name = "ایران معاصر", Slug = "iran", ParentId = f.Harness.TopicId });
        f.Harness.Db.Topics.Add(new Topic { Name = "غیرفعال", Slug = "off", IsActive = false });
        await f.Harness.Db.SaveChangesAsync();

        var data = await f.Service.GetPromptDataAsync();

        Assert.Equal(new[] { "تاریخ", "تاریخ > ایران معاصر", "رسانه" }, data.TopicPaths);
        Assert.Equal(new[] { "کتاب" }, data.Tags);
        Assert.Equal(new[] { "استاد نمونه" }, data.People);
        Assert.Equal(new[] { "کودک", "بزرگسال" }, data.AgeGroups);
        Assert.Equal(new[] { "زیاد" }, data.ImpactLevels);
    }

    // ------------------------------------------------------------ تطبیق با سایت

    [Fact]
    public async Task Analyze_MatchesExistingNames_WithArabicLettersAndSpacing()
    {
        using var f = await StartAsync();
        var data = Data(
            topics: [["تاريخ"]],
            tags: ["كتاب"],
            people: ["استاد  نمونه"],
            ageGroups: ["کودک"],
            impact: "زیاد");

        var preview = await f.Service.AnalyzeAsync(data);

        Assert.Equal(f.Harness.TopicId, Assert.Single(preview.Topics).TopicId);
        Assert.Equal(f.Harness.TagId, Assert.Single(preview.Tags).Id);
        Assert.Equal(f.Harness.PersonId, Assert.Single(preview.People).Id);
        Assert.Equal(new[] { f.Harness.ChildAgeGroupId }, preview.AgeGroupIds);
        Assert.Equal(f.Harness.ImpactLevelId, preview.ImpactLevelId);
        Assert.Empty(preview.Warnings);
        Assert.False(preview.HasCreateSuggestions);
    }

    [Fact]
    public async Task Analyze_UnknownTopicTagAndPerson_BecomeCreateSuggestions_NothingIsCreated()
    {
        using var f = await StartAsync();
        var data = Data(topics: [["اقتصاد"]], tags: ["برچسب تازه"], people: ["شخص تازه"]);

        var preview = await f.Service.AnalyzeAsync(data);

        Assert.True(preview.HasCreateSuggestions);
        var topic = Assert.Single(preview.Topics);
        Assert.False(topic.Exists);
        Assert.Equal(new[] { "اقتصاد" }, topic.MissingSegments);
        Assert.Null(topic.ExistingParentId);
        Assert.False(Assert.Single(preview.Tags).Exists);
        Assert.False(Assert.Single(preview.People).Exists);

        // ساخت خودکار نداریم
        Assert.Equal(2, Count(f.Harness.Db.Topics));
        Assert.Equal(1, Count(f.Harness.Db.Tags));
        Assert.Equal(1, Count(f.Harness.Db.People));
    }

    [Fact]
    public async Task Analyze_PartiallyKnownPath_SuggestsOnlyTheMissingPart()
    {
        using var f = await StartAsync();

        var preview = await f.Service.AnalyzeAsync(Data(topics: [["تاریخ", "ایران معاصر", "انقلاب"]]));

        var topic = Assert.Single(preview.Topics);
        Assert.False(topic.Exists);
        Assert.Equal(f.Harness.TopicId, topic.ExistingParentId);
        Assert.Equal(new[] { "ایران معاصر", "انقلاب" }, topic.MissingSegments);
    }

    [Fact]
    public async Task Analyze_FullPath_MatchesTheNestedTopic()
    {
        using var f = await StartAsync();
        var child = new Topic { Name = "ایران معاصر", Slug = "iran", ParentId = f.Harness.TopicId };
        f.Harness.Db.Topics.Add(child);
        await f.Harness.Db.SaveChangesAsync();

        var preview = await f.Service.AnalyzeAsync(Data(topics: [["تاریخ", "ایران معاصر"]]));

        Assert.Equal(child.Id, Assert.Single(preview.Topics).TopicId);
    }

    [Fact]
    public async Task Analyze_LeafNameOnly_MatchesWhenItIsUniqueInTheTree()
    {
        using var f = await StartAsync();
        var child = new Topic { Name = "ایران معاصر", Slug = "iran", ParentId = f.Harness.TopicId };
        f.Harness.Db.Topics.Add(child);
        await f.Harness.Db.SaveChangesAsync();

        var unique = await f.Service.AnalyzeAsync(Data(topics: [["ایران معاصر"]]));
        Assert.Equal(child.Id, Assert.Single(unique.Topics).TopicId);

        // نام تکراری در دو شاخه: حدس نمی‌زنیم
        f.Harness.Db.Topics.Add(new Topic { Name = "ایران معاصر", Slug = "iran-2", ParentId = f.Harness.SecondTopicId });
        await f.Harness.Db.SaveChangesAsync();

        var ambiguous = await f.Service.AnalyzeAsync(Data(topics: [["ایران معاصر"]]));
        Assert.False(Assert.Single(ambiguous.Topics).Exists);
    }

    [Fact]
    public async Task Analyze_AgeGroups_MatchByNameKeyAndCommonAliases_UnknownOnesWarn()
    {
        using var f = await StartAsync();

        var preview = await f.Service.AnalyzeAsync(Data(ageGroups: ["کودکان", "adult", "کودک", "پیرمرد"]));

        Assert.Equal(new[] { f.Harness.ChildAgeGroupId, f.Harness.AdultAgeGroupId }, preview.AgeGroupIds);
        var warning = Assert.Single(preview.Warnings);
        Assert.Equal(SmartImportIssueCode.AgeGroupUnknown, warning.Code);
        Assert.Equal("پیرمرد", warning.Argument);
    }

    [Fact]
    public async Task Analyze_UnknownImpact_IsAWarning_NotACreateSuggestion()
    {
        using var f = await StartAsync();

        var preview = await f.Service.AnalyzeAsync(Data(impact: "خیلی خیلی زیاد"));

        Assert.Null(preview.ImpactLevelId);
        Assert.Equal(SmartImportIssueCode.ImpactUnknown, Assert.Single(preview.Warnings).Code);
        Assert.Equal(1, Count(f.Harness.Db.ImpactLevels));
    }

    // ------------------------------------------------------------ ساخت پیش‌نویس

    [Fact]
    public async Task CreateDraft_WithoutChoices_SavesADraft_WithTheKnownItemsOnly()
    {
        using var f = await StartAsync();
        var data = Data(
            topics: [["تاریخ"], ["اقتصاد"]],
            tags: ["کتاب", "برچسب تازه"],
            people: ["شخص تازه"],
            ageGroups: ["کودک"],
            impact: "زیاد");

        var result = await f.Service.CreateDraftAsync(data, SmartImportChoices.None, canCreateTaxonomy: true, Actor);

        Assert.True(result.Succeeded);
        Assert.Equal(0, result.CreatedTopics + result.CreatedTags + result.CreatedPeople);

        var model = (await f.Harness.Service.GetForEditAsync(result.Save.Id!.Value))!;
        Assert.Equal(ContentStatus.Draft, model.Status);                 // همیشه پیش‌نویس
        Assert.Equal("عنوان ورودی", model.Title);
        Assert.Equal("خلاصه‌ی ورودی", model.Summary);
        Assert.Equal(ContentFormat.Article, model.Format);
        Assert.Equal(15, model.ReadWatchMinutes);
        Assert.Equal(f.Harness.ImpactLevelId, model.ImpactLevelId);
        Assert.Equal(new[] { f.Harness.TopicId }, model.TopicIds);
        Assert.Equal(new[] { f.Harness.TagId }, model.TagIds);
        Assert.Empty(model.PersonIds);
        Assert.Equal(new[] { f.Harness.ChildAgeGroupId }, model.AgeGroupIds);
        Assert.Contains("متن ورودی", model.Body);
        var source = Assert.Single(model.Sources);
        Assert.Equal("منبع ورودی", source.Title);
        Assert.Equal("https://example.org/s", source.Url);
        Assert.Null(model.ThumbnailUrl);
        Assert.Empty(model.Files);

        // موردهای ناموجود ساخته نشد
        Assert.Equal(2, Count(f.Harness.Db.Topics));
        Assert.Equal(1, Count(f.Harness.Db.Tags));
        Assert.Equal(1, Count(f.Harness.Db.People));
    }

    [Fact]
    public async Task CreateDraft_NeverPublishes_EvenWhenEverythingIsComplete()
    {
        using var f = await StartAsync();

        var result = await f.Service.CreateDraftAsync(Data(topics: [["تاریخ"]]), SmartImportChoices.None, true, Actor);

        var row = Assert.Single((await f.Harness.Service.SearchAsync(null, null, 1, 10)).Items);
        Assert.Equal(result.Save.Id, row.Id);
        Assert.Equal(ContentStatus.Draft, row.Status);
        Assert.Null(row.PublishedAt);
    }

    [Fact]
    public async Task CreateDraft_WithChoices_CreatesAndLinksTheChosenItems()
    {
        using var f = await StartAsync();
        var data = Data(
            topics: [["تاریخ", "ایران معاصر"], ["اقتصاد"]],
            tags: ["برچسب الف", "برچسب ب"],
            people: ["شخص تازه"]);

        // موضوع اول و دوم، برچسب دوم و شخص را تیک می‌زنیم؛ برچسب اول را نه
        var choices = new SmartImportChoices([0, 1], [1], [0]);

        var result = await f.Service.CreateDraftAsync(data, choices, canCreateTaxonomy: true, Actor);

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.CreatedTopics);   // «ایران معاصر» زیر «تاریخ» و «اقتصاد»
        Assert.Equal(1, result.CreatedTags);
        Assert.Equal(1, result.CreatedPeople);

        var model = (await f.Harness.Service.GetForEditAsync(result.Save.Id!.Value))!;
        var db = f.Harness.Db;
        var iran = db.Topics.Single(t => t.Name == "ایران معاصر");
        Assert.Equal(f.Harness.TopicId, iran.ParentId);
        Assert.Null(db.Topics.Single(t => t.Name == "اقتصاد").ParentId);
        Assert.Contains(iran.Id, model.TopicIds);
        Assert.Equal(2, model.TopicIds.Count);

        Assert.Equal("برچسب ب", db.Tags.Single(t => t.Id == Assert.Single(model.TagIds)).Name);
        Assert.Equal(2, Count(db.Tags));         // «برچسب الف» تیک نخورد و ساخته نشد
        Assert.Equal("شخص تازه", db.People.Single(p => p.Id == Assert.Single(model.PersonIds)).Name);
        Assert.Equal(ContentStatus.Draft, model.Status);
    }

    [Fact]
    public async Task CreateDraft_TwoPathsSharingAMissingParent_CreateItOnce()
    {
        using var f = await StartAsync();
        var data = Data(topics: [["جدید", "الف"], ["جدید", "ب"]]);

        var result = await f.Service.CreateDraftAsync(data, new SmartImportChoices([0, 1], [], []), true, Actor);

        Assert.True(result.Succeeded);
        Assert.Equal(3, result.CreatedTopics);   // «جدید» یک‌بار + «الف» + «ب»
        var db = f.Harness.Db;
        Assert.Equal(1, Count(db.Topics.Where(t => t.Name == "جدید")));
        var parent = db.Topics.Single(t => t.Name == "جدید");
        Assert.Equal(parent.Id, db.Topics.Single(t => t.Name == "الف").ParentId);
        Assert.Equal(parent.Id, db.Topics.Single(t => t.Name == "ب").ParentId);
        Assert.Equal(2, (await f.Harness.Service.GetForEditAsync(result.Save.Id!.Value))!.TopicIds.Count);
    }

    [Fact]
    public async Task CreateDraft_WithoutTaxonomyAccess_DoesNotCreate_AndWarns()
    {
        using var f = await StartAsync();
        var data = Data(topics: [["اقتصاد"]], tags: ["برچسب تازه"], people: ["شخص تازه"]);

        var result = await f.Service.CreateDraftAsync(data, new SmartImportChoices([0], [0], [0]), canCreateTaxonomy: false, Actor);

        Assert.True(result.Succeeded);                     // پیش‌نویس ساخته می‌شود
        Assert.Equal(0, result.CreatedTopics + result.CreatedTags + result.CreatedPeople);
        Assert.Equal(3, result.Warnings.Count(w => w.Code == SmartImportIssueCode.CreateNotAllowed));
        Assert.Equal(2, Count(f.Harness.Db.Topics));
        Assert.Equal(1, Count(f.Harness.Db.Tags));
        Assert.Equal(1, Count(f.Harness.Db.People));
    }

    [Fact]
    public async Task CreateDraft_InvalidContent_SavesNothing_AndCreatesNoTaxonomy()
    {
        using var f = await StartAsync();
        var data = Data(title: new string('ا', 201), topics: [["اقتصاد"]], tags: ["برچسب تازه"], people: ["شخص تازه"]);

        var result = await f.Service.CreateDraftAsync(data, new SmartImportChoices([0], [0], [0]), true, Actor);

        Assert.False(result.Succeeded);
        Assert.Equal(ContentSaveError.TitleTooLong, result.Save.Error);
        Assert.Equal(0, Count(f.Harness.Db.ContentItems));
        Assert.Equal(2, Count(f.Harness.Db.Topics));
        Assert.Equal(1, Count(f.Harness.Db.Tags));
        Assert.Equal(1, Count(f.Harness.Db.People));
    }

    [Fact]
    public async Task CreateDraft_ChoiceIndexesThatDoNotExist_AreIgnored()
    {
        using var f = await StartAsync();

        var result = await f.Service.CreateDraftAsync(Data(tags: ["برچسب تازه"]), new SmartImportChoices([5], [9], [3]), true, Actor);

        Assert.True(result.Succeeded);
        Assert.Equal(0, result.CreatedTopics + result.CreatedTags + result.CreatedPeople);
        Assert.Equal(1, Count(f.Harness.Db.Tags));
    }

    [Fact]
    public async Task CreateDraft_TooLongTagName_IsSkipped_WithAWarning_ButTheDraftSurvives()
    {
        using var f = await StartAsync();
        var data = Data(tags: [new string('ب', 61), "برچسب سالم"]);

        var result = await f.Service.CreateDraftAsync(data, new SmartImportChoices([], [0, 1], []), true, Actor);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.CreatedTags);
        Assert.Contains(result.Warnings, w => w.Code == SmartImportIssueCode.CreateFailed);
        Assert.Equal(2, Count(f.Harness.Db.Tags));
    }

    // ------------------------------------------------------------ از متن تا پیش‌نویس

    [Fact]
    public async Task FullPipeline_FromPastedTextToDraft()
    {
        using var f = await StartAsync();
        const string pasted = """
            ```
            [عنوان] جنگ ۱۲ روزه
            [خلاصه] خلاصه
            [قالب] مقاله
            [موضوعات] تاريخ ; رسانه
            [برچسب‌ها] كتاب, تبلیغات
            [شخصیت‌ها] استاد نمونه
            [رده‌ی سنی] بزرگسال
            [اثرگذاری] زیاد
            [مدت] ۱۰
            [منابع]
            - منبع اول | https://example.org/1 | توضیح
            [متن]
            # سرتیتر

            پاراگراف اول.
            ```
            """;

        var parsed = SmartImportParser.Parse(pasted);
        Assert.True(parsed.Succeeded);

        var preview = await f.Service.AnalyzeAsync(parsed.Data!);
        Assert.Equal(2, preview.Topics.Count(t => t.Exists));
        Assert.Equal(1, preview.Tags.Count(t => !t.Exists));   // «تبلیغات»

        var result = await f.Service.CreateDraftAsync(parsed.Data!, SmartImportChoices.None, true, Actor);

        Assert.True(result.Succeeded);
        var model = (await f.Harness.Service.GetForEditAsync(result.Save.Id!.Value))!;
        Assert.Equal("جنگ ۱۲ روزه", model.Title);
        Assert.Equal(10, model.ReadWatchMinutes);
        Assert.Equal(2, model.TopicIds.Count);
        Assert.Equal(new[] { f.Harness.TagId }, model.TagIds);
        Assert.Equal(new[] { f.Harness.PersonId }, model.PersonIds);
        Assert.Equal(new[] { f.Harness.AdultAgeGroupId }, model.AgeGroupIds);
        Assert.Contains("<h2>سرتیتر</h2>", model.Body);
    }
}
