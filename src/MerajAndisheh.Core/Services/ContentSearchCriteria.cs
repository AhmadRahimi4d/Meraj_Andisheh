using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// شرط‌های جستجو و فیلتر بانک محتوا (بخش ۳.۸): بین گروه‌های مختلف «و»، درون یک گروه «یا».
/// نشانی صفحه (/content و /search) از همین مدل ساخته می‌شود؛ شناسه‌ها عددی‌اند.
/// </summary>
public sealed record ContentSearchCriteria(
    string Query,
    IReadOnlyList<int> TopicIds,
    IReadOnlyList<int> TagIds,
    IReadOnlyList<int> PersonIds,
    IReadOnlyList<ContentFormat> Formats,
    IReadOnlyList<int> ImpactLevelIds,
    IReadOnlyList<int> AgeGroupIds,
    ContentSortOrder Sort,
    int Page)
{
    public static ContentSearchCriteria Empty { get; } = new(string.Empty, [], [], [], [], [], [], ContentSortOrder.Newest, 1);

    /// <summary>آیا عبارت جستجو یا هر فیلتری فعال است؟ (ترتیب و صفحه فیلتر حساب نمی‌شوند.)</summary>
    public bool HasAnyFilter =>
        Query.Length > 0 || TopicIds.Count > 0 || TagIds.Count > 0 || PersonIds.Count > 0
        || Formats.Count > 0 || ImpactLevelIds.Count > 0 || AgeGroupIds.Count > 0;

    public ContentSearchCriteria WithPage(int page) => this with { Page = Math.Max(1, page) };

    // حذف یک فیلتر ← برگشت به صفحه‌ی ۱ (برای چیپ‌های فیلتر فعال)
    public ContentSearchCriteria WithoutQuery() => this with { Query = string.Empty, Page = 1 };
    public ContentSearchCriteria WithoutTopic(int id) => this with { TopicIds = TopicIds.Where(x => x != id).ToList(), Page = 1 };
    public ContentSearchCriteria WithoutTag(int id) => this with { TagIds = TagIds.Where(x => x != id).ToList(), Page = 1 };
    public ContentSearchCriteria WithoutPerson(int id) => this with { PersonIds = PersonIds.Where(x => x != id).ToList(), Page = 1 };
    public ContentSearchCriteria WithoutFormat(ContentFormat format) => this with { Formats = Formats.Where(x => x != format).ToList(), Page = 1 };
    public ContentSearchCriteria WithoutImpact(int id) => this with { ImpactLevelIds = ImpactLevelIds.Where(x => x != id).ToList(), Page = 1 };
    public ContentSearchCriteria WithoutAgeGroup(int id) => this with { AgeGroupIds = AgeGroupIds.Where(x => x != id).ToList(), Page = 1 };

    /// <summary>
    /// رشته‌ی Query String این شرط‌ها (با «?» در ابتدا) یا رشته‌ی خالی. مقدارهای پیش‌فرض
    /// (ترتیب «تازه‌ترین» و صفحه‌ی ۱) نوشته نمی‌شوند تا نشانی‌ها کوتاه و پایدار بمانند.
    /// </summary>
    public string ToQueryString()
    {
        var parts = new List<string>();

        if (Query.Length > 0) parts.Add("q=" + Uri.EscapeDataString(Query));
        foreach (var id in TopicIds) parts.Add("topic=" + id);
        foreach (var id in TagIds) parts.Add("tag=" + id);
        foreach (var id in PersonIds) parts.Add("person=" + id);
        foreach (var format in Formats) parts.Add("format=" + (int)format);
        foreach (var id in ImpactLevelIds) parts.Add("impact=" + id);
        foreach (var id in AgeGroupIds) parts.Add("age=" + id);

        var sortToken = ContentCriteriaRules.SortToken(Sort);
        if (sortToken is not null) parts.Add("sort=" + sortToken);
        if (Page > 1) parts.Add("page=" + Page);

        return parts.Count == 0 ? string.Empty : "?" + string.Join("&", parts);
    }
}
