using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Tests;

/// <summary>داده‌ی آزمایشی مشترک برای تست‌های بانک محتوا (مرحله‌ی ۱۲).</summary>
internal static class BrowseTestData
{
    public static readonly DateTime Now = new(2026, 12, 2, 8, 0, 0, DateTimeKind.Utc);

    public static async Task<Topic> AddTopicAsync(AppDbContext db, string name, int? parentId = null, int sortOrder = 1, bool isActive = true)
    {
        var topic = new Topic { Name = name, Slug = "t-" + Guid.NewGuid().ToString("N")[..8], ParentId = parentId, SortOrder = sortOrder, IsActive = isActive };
        db.Topics.Add(topic);
        await db.SaveChangesAsync();
        return topic;
    }

    public static async Task<Tag> AddTagAsync(AppDbContext db, string name)
    {
        var tag = new Tag { Name = name, Slug = "g-" + Guid.NewGuid().ToString("N")[..8] };
        db.Tags.Add(tag);
        await db.SaveChangesAsync();
        return tag;
    }

    public static async Task<Person> AddPersonAsync(AppDbContext db, string name)
    {
        var person = new Person { Name = name, Slug = "p-" + Guid.NewGuid().ToString("N")[..8] };
        db.People.Add(person);
        await db.SaveChangesAsync();
        return person;
    }

    public static async Task<ImpactLevel> AddImpactAsync(AppDbContext db, string name, int sortOrder)
    {
        var impact = new ImpactLevel { Name = name, SortOrder = sortOrder };
        db.ImpactLevels.Add(impact);
        await db.SaveChangesAsync();
        return impact;
    }

    public static async Task<ContentItem> AddContentAsync(
        AppDbContext db,
        int creatorId,
        string slug,
        string title,
        ContentFormat format,
        DateTime publishedAt,
        ContentStatus status = ContentStatus.Published,
        int views = 0,
        int likes = 0,
        int[]? topicIds = null,
        int[]? tagIds = null,
        int[]? personIds = null,
        int[]? ageGroupIds = null,
        int? impactId = null)
    {
        var summary = "خلاصه‌ی " + title;
        var content = new ContentItem
        {
            Title = title,
            Slug = slug,
            Summary = summary,
            Format = format,
            Status = status,
            PublishedAt = publishedAt,
            SearchText = SearchTextNormalizer.Build([title, summary]),
            ViewCount = views,
            LikeCount = likes,
            ImpactLevelId = impactId,
            CreatedById = creatorId,
            CreatedAt = Now,
            UpdatedAt = Now,
            Topics = (topicIds ?? []).Select(id => new ContentTopic { TopicId = id }).ToList(),
            Tags = (tagIds ?? []).Select(id => new ContentTag { TagId = id }).ToList(),
            People = (personIds ?? []).Select(id => new ContentPerson { PersonId = id }).ToList(),
            AgeGroups = (ageGroupIds ?? []).Select(id => new ContentAgeGroup { AgeGroupId = id }).ToList()
        };

        db.ContentItems.Add(content);
        await db.SaveChangesAsync();
        return content;
    }

    public static async Task<Dictionary<string, AgeGroupOption>> LoadAgeGroupsAsync(AppDbContext db)
        => (await db.AgeGroups.AsNoTracking().ToListAsync())
            .ToDictionary(a => a.Key, a => new AgeGroupOption(a.Id, a.Key, a.Name, a.MinAge, a.MaxAge, a.ThemeKey, a.SortOrder));

    public static async Task<TopicTree> LoadTreeAsync(AppDbContext db)
    {
        var rows = await db.Topics.AsNoTracking().ToListAsync();
        return TopicTree.Build(
            rows.Select(r => new TopicNode(r.Id, r.ParentId, r.Name, r.SortOrder)),
            rows.Where(r => !r.IsActive).Select(r => r.Id));
    }
}
