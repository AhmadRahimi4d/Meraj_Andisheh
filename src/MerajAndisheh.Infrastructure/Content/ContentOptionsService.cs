using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>خواندن گزینه‌های انتخابیِ فرم محتوا: موضوعات (درختی)، برچسب‌ها، شخصیت‌ها، سطوح اثرگذاری و رده‌های سنی.</summary>
public sealed class ContentOptionsService(AppDbContext db)
{
    public async Task<ContentFormOptions> GetAsync(CancellationToken cancellationToken = default)
    {
        var topics = await db.Topics
            .AsNoTracking()
            .Select(t => new { t.Id, t.ParentId, t.Name, t.SortOrder, t.IsActive })
            .ToListAsync(cancellationToken);

        var byId = topics.ToDictionary(t => t.Id);
        var topicOptions = TopicTreeRules
            .Flatten(topics.Select(t => new TopicNode(t.Id, t.ParentId, t.Name, t.SortOrder)))
            .Select(e => new ContentOption(e.Node.Id, e.Node.Name, e.Depth, byId[e.Node.Id].IsActive))
            .ToList();

        var tags = await db.Tags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new ContentOption(t.Id, t.Name, 0, true))
            .ToListAsync(cancellationToken);

        var people = await db.People
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new ContentOption(p.Id, p.Name, 0, true))
            .ToListAsync(cancellationToken);

        var impactLevels = await db.ImpactLevels
            .AsNoTracking()
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Id)
            .Select(i => new ContentOption(i.Id, i.Name, 0, true))
            .ToListAsync(cancellationToken);

        var ageGroups = await db.AgeGroups
            .AsNoTracking()
            .OrderBy(a => a.SortOrder)
            .ThenBy(a => a.Id)
            .Select(a => new ContentOption(a.Id, a.Name, 0, a.IsActive))
            .ToListAsync(cancellationToken);

        return new ContentFormOptions(topicOptions, tags, people, impactLevels, ageGroups);
    }
}
