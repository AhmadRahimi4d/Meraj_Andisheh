using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// پاک‌سازی مقدارهای Query String به <see cref="ContentSearchCriteria"/>ی امن (بخش ۳.۸). منطق خالص.
/// مقدار نامعتبر بی‌صدا کنار گذاشته می‌شود؛ نشانی دست‌کاری‌شده هرگز خطا نمی‌دهد.
/// </summary>
public static class ContentCriteriaRules
{
    private const string ViewsToken = "views";
    private const string LikesToken = "likes";

    public static ContentSearchCriteria Clean(
        string? query,
        IEnumerable<int>? topicIds,
        IEnumerable<int>? tagIds,
        IEnumerable<int>? personIds,
        IEnumerable<int>? formats,
        IEnumerable<int>? impactLevelIds,
        IEnumerable<int>? ageGroupIds,
        string? sort,
        int? page)
    {
        return new ContentSearchCriteria(
            CleanQuery(query),
            CleanIds(topicIds),
            CleanIds(tagIds),
            CleanIds(personIds),
            CleanFormats(formats),
            CleanIds(impactLevelIds),
            CleanIds(ageGroupIds),
            ParseSort(sort),
            Math.Clamp(page ?? 1, 1, ContentSearchLimits.MaxPage));
    }

    /// <summary>
    /// فقط شناسه‌های شناخته‌شده را نگه می‌دارد (موضوع، برچسب، شخصیت، اثرگذاری و رده‌ی سنیِ موجود و فعال)؛
    /// بقیه حذف می‌شوند تا چیپ و فیلتر ناموجود نداشته باشیم.
    /// </summary>
    public static ContentSearchCriteria Restrict(
        ContentSearchCriteria criteria,
        IReadOnlySet<int> knownTopicIds,
        IReadOnlySet<int> knownTagIds,
        IReadOnlySet<int> knownPersonIds,
        IReadOnlySet<int> knownImpactLevelIds,
        IReadOnlySet<int> knownAgeGroupIds)
    {
        return criteria with
        {
            TopicIds = criteria.TopicIds.Where(knownTopicIds.Contains).ToList(),
            TagIds = criteria.TagIds.Where(knownTagIds.Contains).ToList(),
            PersonIds = criteria.PersonIds.Where(knownPersonIds.Contains).ToList(),
            ImpactLevelIds = criteria.ImpactLevelIds.Where(knownImpactLevelIds.Contains).ToList(),
            AgeGroupIds = criteria.AgeGroupIds.Where(knownAgeGroupIds.Contains).ToList()
        };
    }

    public static string CleanQuery(string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return string.Empty;

        var collapsed = string.Join(' ', query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed.Length <= ContentSearchLimits.MaxQueryLength
            ? collapsed
            : collapsed[..ContentSearchLimits.MaxQueryLength].TrimEnd();
    }

    public static IReadOnlyList<int> CleanIds(IEnumerable<int>? ids)
        => ids is null
            ? []
            : ids.Where(id => id > 0).Distinct().Take(ContentSearchLimits.MaxIdsPerFilter).ToList();

    public static IReadOnlyList<ContentFormat> CleanFormats(IEnumerable<int>? values)
    {
        if (values is null) return [];

        return values
            .Where(v => v is >= 1 and <= byte.MaxValue && Enum.IsDefined(typeof(ContentFormat), (byte)v))
            .Distinct()
            .Select(v => (ContentFormat)(byte)v)
            .ToList();
    }

    public static ContentSortOrder ParseSort(string? token) => token?.Trim().ToLowerInvariant() switch
    {
        ViewsToken => ContentSortOrder.MostViewed,
        LikesToken => ContentSortOrder.MostLiked,
        _ => ContentSortOrder.Newest
    };

    /// <summary>نشان ترتیب در نشانی صفحه؛ برای «تازه‌ترین» (پیش‌فرض) null.</summary>
    public static string? SortToken(ContentSortOrder sort) => sort switch
    {
        ContentSortOrder.MostViewed => ViewsToken,
        ContentSortOrder.MostLiked => LikesToken,
        _ => null
    };
}
