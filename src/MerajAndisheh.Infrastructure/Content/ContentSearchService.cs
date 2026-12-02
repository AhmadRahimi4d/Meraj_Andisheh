using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>
/// جستجو و فیلتر بانک محتوا (مرحله‌ی ۱۲؛ بخش‌های ۳.۲، ۳.۷ و ۳.۸).
/// فقط محتوای منتشرشده؛ قاعده‌ی رده‌ی سنی (کودک: فیلتر سخت) همیشه اعمال می‌شود.
/// بین گروه‌های فیلتر «و»؛ درون یک گروه «یا»؛ انتخاب موضوع والد، زیرموضوع‌ها را هم می‌آورد.
/// </summary>
public sealed class ContentSearchService(AppDbContext db) : IContentSearchService
{
    public async Task<PagedResult<ContentCardRow>> SearchAsync(
        ContentSearchCriteria criteria,
        AgeGroupOption ageGroup,
        TopicTree topics,
        CancellationToken cancellationToken = default)
    {
        var query = PublishedFor(ageGroup);

        // هر کلمه‌ی جستجو باید در SearchText باشد (و بین کلمه‌ها)
        foreach (var word in SearchQueryParser.Words(criteria.Query))
        {
            var w = word;
            query = query.Where(c => c.SearchText.Contains(w));
        }

        if (criteria.TopicIds.Count > 0)
        {
            var topicIds = topics.IdsWithDescendants(criteria.TopicIds).ToList();
            query = query.Where(c => c.Topics.Any(t => topicIds.Contains(t.TopicId)));
        }

        if (criteria.TagIds.Count > 0)
        {
            var tagIds = criteria.TagIds.ToList();
            query = query.Where(c => c.Tags.Any(t => tagIds.Contains(t.TagId)));
        }

        if (criteria.PersonIds.Count > 0)
        {
            var personIds = criteria.PersonIds.ToList();
            query = query.Where(c => c.People.Any(p => personIds.Contains(p.PersonId)));
        }

        if (criteria.Formats.Count > 0)
        {
            var formats = criteria.Formats.ToList();
            query = query.Where(c => formats.Contains(c.Format));
        }

        if (criteria.ImpactLevelIds.Count > 0)
        {
            var impactIds = criteria.ImpactLevelIds.ToList();
            query = query.Where(c => c.ImpactLevelId.HasValue && impactIds.Contains(c.ImpactLevelId.Value));
        }

        // فیلتر رده‌ی سنی: هدف صریح یا بدون هدف (مثل قاعده‌ی ۳.۲)؛ برای کودک نادیده گرفته می‌شود (فیلتر سخت برنده است)
        if (!ageGroup.IsChild && criteria.AgeGroupIds.Count > 0)
        {
            var ageIds = criteria.AgeGroupIds.ToList();
            query = query.Where(c => !c.AgeGroups.Any() || c.AgeGroups.Any(a => ageIds.Contains(a.AgeGroupId)));
        }

        var ordered = Order(query, criteria.Sort, ageGroup);

        var total = await query.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(total / (double)ContentSearchLimits.PageSize);
        var page = Math.Clamp(criteria.Page, 1, Math.Max(1, totalPages));

        var rows = await ordered
            .Skip((page - 1) * ContentSearchLimits.PageSize)
            .Take(ContentSearchLimits.PageSize)
            .Select(c => new ContentCardRow(c.Id, c.Title, c.Slug, c.Summary, c.Format, c.ThumbnailKey, c.ReadWatchMinutes, c.PublishedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<ContentCardRow>(rows, page, ContentSearchLimits.PageSize, total);
    }

    public async Task<ContentFilterOptions> GetFilterOptionsAsync(CancellationToken cancellationToken = default)
    {
        var tags = await db.Tags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new FilterOption(t.Id, t.Name))
            .ToListAsync(cancellationToken);

        var people = await db.People
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new FilterOption(p.Id, p.Name))
            .ToListAsync(cancellationToken);

        var impacts = await db.ImpactLevels
            .AsNoTracking()
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Id)
            .Select(i => new FilterOption(i.Id, i.Name))
            .ToListAsync(cancellationToken);

        return new ContentFilterOptions(tags, people, impacts);
    }

    public async Task<IReadOnlyList<SearchSuggestion>> SuggestAsync(
        string? query,
        AgeGroupOption ageGroup,
        TopicTree topics,
        CancellationToken cancellationToken = default)
    {
        if (!SuggestionRules.IsLongEnough(query)) return [];

        var words = SearchQueryParser.Words(query);
        if (words.Count == 0) return [];

        var topicMatches = topics.Entries
            .Where(e => SearchQueryParser.MatchesAll(SearchTextNormalizer.Normalize(e.Node.Name), words))
            .Take(SuggestionRules.MaxTopics)
            .Select(e => new SearchSuggestion(SuggestionKind.Topic, e.Node.Name, e.Node.Id.ToString()))
            .ToList();

        // شخصیت‌ها کم‌اند؛ نام‌ها خوانده و در حافظه با همان نرمال‌سازی مقایسه می‌شوند
        var people = await db.People
            .AsNoTracking()
            .Select(p => new { p.Id, p.Name })
            .ToListAsync(cancellationToken);

        var personMatches = people
            .Where(p => SearchQueryParser.MatchesAll(SearchTextNormalizer.Normalize(p.Name), words))
            .Take(SuggestionRules.MaxPeople)
            .Select(p => new SearchSuggestion(SuggestionKind.Person, p.Name, p.Id.ToString()))
            .ToList();

        var contentQuery = PublishedFor(ageGroup);
        foreach (var word in words)
        {
            var w = word;
            contentQuery = contentQuery.Where(c => c.SearchText.Contains(w));
        }

        var contentMatches = await contentQuery
            .OrderByAgeGroupPriority(ageGroup)
            .Take(SuggestionRules.MaxItems)
            .Select(c => new { c.Title, c.Slug })
            .ToListAsync(cancellationToken);

        return SuggestionRules.Mix(
            topicMatches,
            personMatches,
            contentMatches.Select(c => new SearchSuggestion(SuggestionKind.Content, c.Title, c.Slug)));
    }

    /// <summary>محتوای منتشرشده‌ی مجاز برای رده‌ی سنی (پایه‌ی همه‌ی فهرست‌های عمومی).</summary>
    private IQueryable<ContentItem> PublishedFor(AgeGroupOption ageGroup)
        => db.ContentItems
            .AsNoTracking()
            .Where(c => c.Status == ContentStatus.Published)
            .VisibleForAgeGroup(ageGroup);

    private static IOrderedQueryable<ContentItem> Order(IQueryable<ContentItem> query, ContentSortOrder sort, AgeGroupOption ageGroup)
        => sort switch
        {
            // «تازه‌ترین»: ترتیب سه‌گروهی رده‌ی سنی (۳.۲)
            ContentSortOrder.Newest => query.OrderByAgeGroupPriority(ageGroup),

            // «پربازدیدترین» و «پرلایک‌ترین»: فقط شمارنده؛ در تساوی جدیدتر اول
            ContentSortOrder.MostViewed => query
                .OrderByDescending(c => c.ViewCount)
                .ThenByDescending(c => c.PublishedAt)
                .ThenByDescending(c => c.Id),

            _ => query
                .OrderByDescending(c => c.LikeCount)
                .ThenByDescending(c => c.PublishedAt)
                .ThenByDescending(c => c.Id)
        };
}
