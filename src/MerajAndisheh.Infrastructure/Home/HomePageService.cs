using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Home;

/// <summary>
/// داده‌ی صفحه‌ی اصلی (مرحله‌ی ۱۸). اسلاید: فعال و بدون رده‌ی سنی یا هم‌رده‌ی بیننده.
/// قفسه: نمایان و دارای حداقل یک محتوای منتشرشده‌ی مجاز برای رده‌ی سنی (کودک: فیلتر سخت؛ بقیه: اولویت سه‌گروهی ۳.۲).
/// «برترین‌های هفته» فقط بازدیدهای شمرده‌شده‌ی ۷ روز اخیر را می‌شمارد (۳.۱۱).
/// </summary>
public sealed class HomePageService(AppDbContext db, IClock clock) : IHomePageService
{
    public async Task<HomePageView> GetAsync(AgeGroupOption ageGroup, TopicTree topics, CancellationToken cancellationToken = default)
    {
        var slides = await GetSlidesAsync(ageGroup, cancellationToken);

        var perShelf = HomeRules.ItemsPerShelf(
            await db.SiteSettings
                .AsNoTracking()
                .Where(s => s.Key == SiteSettingKeys.HomeItemsPerShelf)
                .Select(s => s.Value)
                .FirstOrDefaultAsync(cancellationToken));

        var shelves = await db.HomeShelves
            .AsNoTracking()
            .Where(s => s.IsVisible)
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);

        var views = new List<HomeShelfView>();
        foreach (var shelf in shelves)
        {
            var items = await LoadItemsAsync(shelf, ageGroup, topics, perShelf, cancellationToken);
            if (items.Count == 0) continue; // قفسه‌ی خالی نمایش داده نمی‌شود

            views.Add(new HomeShelfView(shelf.Id, shelf.Title, shelf.Type, shelf.TopicId, items));
        }

        return new HomePageView(slides, views);
    }

    private async Task<IReadOnlyList<HeroSlideView>> GetSlidesAsync(AgeGroupOption ageGroup, CancellationToken cancellationToken)
    {
        var groupId = ageGroup.Id;

        var rows = await db.HeroSlides
            .AsNoTracking()
            .Where(s => s.IsActive && (!s.AgeGroups.Any() || s.AgeGroups.Any(g => g.AgeGroupId == groupId)))
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);

        var slides = new List<HeroSlideView>(rows.Count);
        foreach (var row in rows)
        {
            var imageUrl = StorageKeyRules.PublicUrlFor(row.ImageKey);
            if (imageUrl is null) continue; // کلید تصویر نامعتبر

            slides.Add(new HeroSlideView(row.Id, row.Title, row.Subtitle, imageUrl, row.LinkUrl));
        }

        return slides;
    }

    private Task<List<ContentCardRow>> LoadItemsAsync(
        HomeShelf shelf, AgeGroupOption ageGroup, TopicTree topics, int take, CancellationToken cancellationToken)
    {
        switch (shelf.Type)
        {
            case HomeShelfType.Personalized:
                // مرحله‌ی ۲۰ فعالش می‌کند؛ تا آن موقع قفسه همیشه خالی (و در صفحه پنهان) است
                return Task.FromResult(new List<ContentCardRow>());

            case HomeShelfType.Trending:
                return LoadTrendingAsync(ageGroup, take, cancellationToken);

            case HomeShelfType.Featured:
                return ToCards(Published(ageGroup).Where(c => c.IsFeatured).OrderByAgeGroupPriority(ageGroup), take, cancellationToken);

            case HomeShelfType.ByTopic:
                if (shelf.TopicId is not int topicId || !topics.Contains(topicId))
                    return Task.FromResult(new List<ContentCardRow>());

                var topicIds = topics.IdsWithDescendants(topicId).ToList();
                return ToCards(
                    Published(ageGroup).Where(c => c.Topics.Any(t => topicIds.Contains(t.TopicId))).OrderByAgeGroupPriority(ageGroup),
                    take, cancellationToken);

            default: // Latest
                return ToCards(Published(ageGroup).OrderByAgeGroupPriority(ageGroup), take, cancellationToken);
        }
    }

    private async Task<List<ContentCardRow>> LoadTrendingAsync(AgeGroupOption ageGroup, int take, CancellationToken cancellationToken)
    {
        var since = HomeRules.TrendingSince(clock.UtcNow);

        // بازدیدهای شمرده‌شده‌ی ۷ روز اخیر به ازای هر محتوا
        var counts = db.ViewEvents
            .AsNoTracking()
            .Where(v => v.IsCounted && v.OccurredAt >= since)
            .GroupBy(v => v.ContentId)
            .Select(g => new { ContentId = g.Key, Views = g.Count() });

        var query = from c in Published(ageGroup)
                    join x in counts on c.Id equals x.ContentId
                    orderby x.Views descending, c.PublishedAt descending, c.Id descending
                    select new ContentCardRow(c.Id, c.Title, c.Slug, c.Summary, c.Format, c.ThumbnailKey, c.ReadWatchMinutes, c.PublishedAt);

        return await query.Take(take).ToListAsync(cancellationToken);
    }

    private static Task<List<ContentCardRow>> ToCards(IQueryable<ContentItem> ordered, int take, CancellationToken cancellationToken)
        => ordered
            .Take(take)
            .Select(c => new ContentCardRow(c.Id, c.Title, c.Slug, c.Summary, c.Format, c.ThumbnailKey, c.ReadWatchMinutes, c.PublishedAt))
            .ToListAsync(cancellationToken);

    /// <summary>محتوای منتشرشده‌ی مجاز برای رده‌ی سنی (پایه‌ی همه‌ی قفسه‌ها).</summary>
    private IQueryable<ContentItem> Published(AgeGroupOption ageGroup)
        => db.ContentItems
            .AsNoTracking()
            .Where(c => c.Status == ContentStatus.Published)
            .VisibleForAgeGroup(ageGroup);
}
