using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.AgeGate;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Browsing;

/// <summary>
/// پایه‌ی مشترک صفحه‌ی بانک محتوا (/content) و نتایج جستجو (/search) — مرحله‌ی ۱۲.
/// ورودی: Query String (q، topic، tag، person، format، impact، age، sort، page؛ شناسه‌ها عددی).
/// مقدار نامعتبر بی‌صدا کنار گذاشته می‌شود. خروجی: نتیجه‌ی صفحه‌بندی‌شده، گزینه‌های فیلتر، چیپ‌ها و نوار مسیر.
/// </summary>
public abstract class ContentBrowsePageModel(
    IAgeContextAccessor ageContexts,
    ITopicCatalog topicCatalog,
    IContentSearchService search,
    IStringLocalizer<SharedResource> localizer) : PageModel
{
    // ---------- ورودی (Query String) ----------
    [BindProperty(Name = "q", SupportsGet = true)] public string? QueryText { get; set; }
    [BindProperty(Name = "topic", SupportsGet = true)] public List<int>? TopicValues { get; set; }
    [BindProperty(Name = "tag", SupportsGet = true)] public List<int>? TagValues { get; set; }
    [BindProperty(Name = "person", SupportsGet = true)] public List<int>? PersonValues { get; set; }
    [BindProperty(Name = "format", SupportsGet = true)] public List<int>? FormatValues { get; set; }
    [BindProperty(Name = "impact", SupportsGet = true)] public List<int>? ImpactValues { get; set; }
    [BindProperty(Name = "age", SupportsGet = true)] public List<int>? AgeValues { get; set; }
    [BindProperty(Name = "sort", SupportsGet = true)] public string? SortValue { get; set; }
    [BindProperty(Name = "page", SupportsGet = true)] public int? PageValue { get; set; }

    /// <summary>نشانی پایه‌ی همین صفحه (/content یا /search).</summary>
    public abstract string BasePath { get; }

    /// <summary>کلید resx عنوان صفحه.</summary>
    public abstract string TitleKey { get; }

    // ---------- خروجی ----------
    public AgeContext Age { get; private set; } = null!;
    public TopicTree Tree { get; private set; } = TopicTree.Empty;
    public ContentFilterOptions Options { get; private set; } = new([], [], []);
    public ContentSearchCriteria Criteria { get; private set; } = ContentSearchCriteria.Empty;
    public PagedResult<ContentCardRow> Result { get; private set; } = new([], 1, ContentSearchLimits.PageSize, 0);
    public IReadOnlyList<ActiveFilterChip> Chips { get; private set; } = [];
    public IReadOnlyList<TopicNode> BreadcrumbTopics { get; private set; } = [];

    /// <summary>رده‌های سنی قابل انتخاب در فیلتر؛ برای کاربر کودک خالی است (فیلتر سخت برنده است).</summary>
    public IReadOnlyList<AgeGroupOption> AgeFilterGroups { get; private set; } = [];

    public IReadOnlyList<ContentFormat> AllFormats { get; } = Enum.GetValues<ContentFormat>();

    public string UrlFor(ContentSearchCriteria criteria) => BasePath + criteria.ToQueryString();

    public string PageUrl(int page) => UrlFor(Criteria.WithPage(page));

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Age = await ageContexts.GetAsync(HttpContext);
        Tree = await topicCatalog.GetTreeAsync(cancellationToken);
        Options = await search.GetFilterOptionsAsync(cancellationToken);

        var ageGroup = Age.Current ?? AgeGroupDefaults.Neutral;
        AgeFilterGroups = ageGroup.IsChild ? [] : Age.Groups;

        var cleaned = ContentCriteriaRules.Clean(
            QueryText, TopicValues, TagValues, PersonValues, FormatValues, ImpactValues, AgeValues, SortValue, PageValue);

        Criteria = ContentCriteriaRules.Restrict(
            cleaned,
            knownTopicIds: Tree.Entries.Select(e => e.Node.Id).ToHashSet(),
            knownTagIds: Options.Tags.Select(t => t.Id).ToHashSet(),
            knownPersonIds: Options.People.Select(p => p.Id).ToHashSet(),
            knownImpactLevelIds: Options.ImpactLevels.Select(i => i.Id).ToHashSet(),
            knownAgeGroupIds: AgeFilterGroups.Select(a => a.Id).ToHashSet());

        Result = await search.SearchAsync(Criteria, ageGroup, Tree, cancellationToken);

        // شماره‌ی صفحه‌ی خارج از محدوده به آخرین صفحه برگشته است
        Criteria = Criteria.WithPage(Result.Page);

        Chips = BuildChips();
        BreadcrumbTopics = Criteria.TopicIds.Count == 1 ? Tree.PathTo(Criteria.TopicIds[0]) : [];

        return Page();
    }

    private List<ActiveFilterChip> BuildChips()
    {
        var c = Criteria;
        var chips = new List<ActiveFilterChip>();

        if (c.Query.Length > 0)
            chips.Add(Chip("Browse.Chip.Query", c.Query, c.WithoutQuery()));

        foreach (var id in c.TopicIds)
        {
            var name = Tree.Find(id)?.Name;
            if (name is not null) chips.Add(Chip("Browse.Chip.Topic", name, c.WithoutTopic(id)));
        }

        foreach (var id in c.TagIds)
        {
            var name = Options.Tags.FirstOrDefault(t => t.Id == id)?.Name;
            if (name is not null) chips.Add(Chip("Browse.Chip.Tag", name, c.WithoutTag(id)));
        }

        foreach (var id in c.PersonIds)
        {
            var name = Options.People.FirstOrDefault(p => p.Id == id)?.Name;
            if (name is not null) chips.Add(Chip("Browse.Chip.Person", name, c.WithoutPerson(id)));
        }

        foreach (var format in c.Formats)
            chips.Add(Chip("Browse.Chip.Format", localizer["Format." + format].Value, c.WithoutFormat(format)));

        foreach (var id in c.ImpactLevelIds)
        {
            var name = Options.ImpactLevels.FirstOrDefault(i => i.Id == id)?.Name;
            if (name is not null) chips.Add(Chip("Browse.Chip.Impact", name, c.WithoutImpact(id)));
        }

        foreach (var id in c.AgeGroupIds)
        {
            var name = AgeFilterGroups.FirstOrDefault(a => a.Id == id)?.Name;
            if (name is not null) chips.Add(Chip("Browse.Chip.Age", name, c.WithoutAgeGroup(id)));
        }

        return chips;
    }

    private ActiveFilterChip Chip(string resourceKey, string value, ContentSearchCriteria withoutThis)
        => new(localizer[resourceKey, value].Value, UrlFor(withoutThis));
}
