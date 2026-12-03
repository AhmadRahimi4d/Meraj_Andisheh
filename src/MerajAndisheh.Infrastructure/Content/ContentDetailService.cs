using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>
/// صفحه‌ی جزئیات محتوا (مرحله‌ی ۱۳). همه‌ی پرس‌وجوها فقط محتوای «منتشرشده‌ی مجاز برای رده‌ی سنی» را می‌بینند؛
/// پس پیش‌نویس، بایگانی‌شده و محتوای غیرمجاز برای کودک هرگز بیرون نمی‌آید (۴۰۴).
/// </summary>
public sealed class ContentDetailService(AppDbContext db) : IContentDetailService
{
    public async Task<ContentDetail?> GetBySlugAsync(string? slug, AgeGroupOption ageGroup, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug)) return null;

        var item = await PublishedFor(ageGroup)
            .Where(c => c.Slug == slug)
            .Include(c => c.ImpactLevel)
            .Include(c => c.Sources)
            .Include(c => c.Files)
            .Include(c => c.Topics)
            .Include(c => c.Tags).ThenInclude(t => t.Tag)
            .Include(c => c.People).ThenInclude(p => p.Person)
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);

        if (item is null) return null;

        return new ContentDetail(
            item.Id,
            item.Title,
            item.Slug,
            item.Summary,
            item.Body,
            item.Format,
            item.ImpactLevel?.Name,
            item.PublishedAt,
            item.ReadWatchMinutes,
            item.ThumbnailKey,
            item.LanguageCode,
            item.Sources
                .OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
                .Select(s => new ContentSourceView(s.Title, s.Url, s.Note, s.SortOrder))
                .ToList(),
            item.Files
                .OrderBy(f => f.SortOrder).ThenBy(f => f.Id)
                .Select(f => new ContentFileView(
                    f.Id, f.Kind, f.StorageType, f.StorageKey, f.ExternalUrl,
                    f.OriginalFileName, f.MimeType, f.SizeBytes, f.IsDownloadable, f.SortOrder))
                .ToList(),
            item.Topics.Select(t => t.TopicId).ToList(),
            item.Tags.Select(t => new FilterOption(t.TagId, t.Tag.Name)).OrderBy(t => t.Name).ToList(),
            item.People.Select(p => new FilterOption(p.PersonId, p.Person.Name)).OrderBy(p => p.Name).ToList());
    }

    public async Task<IReadOnlyList<ContentCardRow>> GetRelatedAsync(
        int contentId, IReadOnlyCollection<int> topicIds, AgeGroupOption ageGroup, int take, CancellationToken cancellationToken = default)
    {
        if (topicIds.Count == 0 || take <= 0) return [];

        var ids = topicIds.ToList();

        return await PublishedFor(ageGroup)
            .Where(c => c.Id != contentId && c.Topics.Any(t => ids.Contains(t.TopicId)))
            .OrderByDescending(c => c.Topics.Count(t => ids.Contains(t.TopicId)))
            .ThenByDescending(c => c.PublishedAt)
            .ThenByDescending(c => c.Id)
            .Take(take)
            .Select(c => new ContentCardRow(c.Id, c.Title, c.Slug, c.Summary, c.Format, c.ThumbnailKey, c.ReadWatchMinutes, c.PublishedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<StreamableFile?> FindStreamableFileAsync(int fileId, AgeGroupOption ageGroup, CancellationToken cancellationToken = default)
    {
        var storageKey = await PublishedFor(ageGroup)
            .SelectMany(c => c.Files)
            .Where(f => f.Id == fileId
                        && (f.Kind == FileKind.Main || f.Kind == FileKind.Preview)
                        && f.StorageType != StorageType.External
                        && f.StorageKey != null)
            .Select(f => f.StorageKey)
            .FirstOrDefaultAsync(cancellationToken);

        // کلید باید الگوی سخت‌گیرانه‌ی ذخیره‌سازی را داشته باشد و پسوندش پخش‌پذیر باشد (فایل Word، zip و ... هرگز از /stream نمی‌آید)
        var extension = StorageKeyRules.ExtensionOf(storageKey);
        if (storageKey is null || extension is null || !MediaPlayerRules.IsStreamable(extension)) return null;

        return new StreamableFile(storageKey, FileTypeRules.MimeTypeFor(extension));
    }

    /// <summary>محتوای منتشرشده‌ی مجاز برای رده‌ی سنی (پایه‌ی همه‌ی پرس‌وجوهای عمومی).</summary>
    private IQueryable<ContentItem> PublishedFor(AgeGroupOption ageGroup)
        => db.ContentItems
            .AsNoTracking()
            .Where(c => c.Status == ContentStatus.Published)
            .VisibleForAgeGroup(ageGroup);
}
