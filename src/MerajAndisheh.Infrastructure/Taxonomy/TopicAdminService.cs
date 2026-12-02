using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>
/// مدیریت موضوعات درختی (taxonomy.manage): فهرست، افزودن، ویرایش، تغییر والد، ترتیب و فعال/غیرفعال.
/// (مرحله‌ی ۱۲) بعد از هر ذخیره، درخت نگهداری‌شده‌ی سایت باطل می‌شود.
/// قانون حذف (۶.۷): موضوعی که زیرموضوع یا محتوا دارد حذف نمی‌شود؛ فقط «غیرفعال» می‌شود.
/// </summary>
public sealed class TopicAdminService(AppDbContext db, ILogger<TopicAdminService> logger, ITopicCatalog? catalog = null)
{
    private const int SlugMaxLength = 150; // هم‌اندازه‌ی ستون Topic.Slug

    /// <summary>همه‌ی موضوعات به‌صورت درختِ مسطح (والد پیش از فرزندان، هم‌ردیف‌ها به ترتیب نمایش).</summary>
    public async Task<IReadOnlyList<TopicRow>> ListAsync(CancellationToken cancellationToken = default)
    {
        var topics = await db.Topics
            .AsNoTracking()
            .Select(t => new { t.Id, t.ParentId, t.Name, t.Slug, t.Icon, t.SortOrder, t.IsActive })
            .ToListAsync(cancellationToken);

        var contentCounts = await db.ContentTopics
            .GroupBy(c => c.TopicId)
            .Select(g => new { TopicId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TopicId, x => x.Count, cancellationToken);

        var childCounts = topics
            .Where(t => t.ParentId != null)
            .GroupBy(t => t.ParentId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        var byId = topics.ToDictionary(t => t.Id);
        var tree = TopicTreeRules.Flatten(topics.Select(t => new TopicNode(t.Id, t.ParentId, t.Name, t.SortOrder)));

        return tree.Select(entry =>
        {
            var t = byId[entry.Node.Id];
            return new TopicRow(
                t.Id, t.ParentId, entry.Depth, t.Name, t.Slug, t.Icon, t.SortOrder, t.IsActive,
                childCounts.GetValueOrDefault(t.Id),
                contentCounts.GetValueOrDefault(t.Id));
        }).ToList();
    }

    public async Task<TopicRow?> GetAsync(int id, CancellationToken cancellationToken = default)
        => (await ListAsync(cancellationToken)).FirstOrDefault(t => t.Id == id);

    /// <summary>
    /// موضوع‌هایی که می‌شود به‌عنوان والد انتخاب کرد، به ترتیب درخت. هنگام ویرایش، خودِ موضوع و نوادگانش حذف می‌شوند
    /// (چون والد شدن آن‌ها حلقه می‌سازد). editingId خالی یعنی موضوع جدید.
    /// </summary>
    public async Task<IReadOnlyList<TopicRow>> ParentOptionsAsync(int? editingId, CancellationToken cancellationToken = default)
    {
        var rows = await ListAsync(cancellationToken);
        if (editingId is null) return rows;

        var nodes = rows.Select(r => new TopicNode(r.Id, r.ParentId, r.Name, r.SortOrder)).ToList();
        var excluded = TopicTreeRules.DescendantIds(nodes, editingId.Value);
        excluded = new HashSet<int>(excluded) { editingId.Value };

        return rows.Where(r => !excluded.Contains(r.Id)).ToList();
    }

    public async Task<TaxonomyResult> SaveAsync(TopicSaveRequest request, int actingUserId, CancellationToken cancellationToken = default)
    {
        var name = TaxonomyNameRules.Clean(request.Name);
        var icon = TaxonomyNameRules.Clean(request.Icon);

        var nameError = TaxonomyNameRules.ValidateName(name, TaxonomyNameRules.TopicNameMaxLength);
        if (nameError is not null)
        {
            return TaxonomyResult.Fail(nameError.Value,
                nameError == TaxonomyError.NameTooLong ? TaxonomyNameRules.TopicNameMaxLength : null);
        }

        if (icon.Length > TaxonomyNameRules.IconMaxLength)
            return TaxonomyResult.Fail(TaxonomyError.IconTooLong, TaxonomyNameRules.IconMaxLength);

        if (!TaxonomyNameRules.IsValidSortOrder(request.SortOrder))
            return TaxonomyResult.Fail(TaxonomyError.SortOrderInvalid);

        var topics = await db.Topics.ToListAsync(cancellationToken);

        Topic? entity = null;
        if (request.Id is not null)
        {
            entity = topics.FirstOrDefault(t => t.Id == request.Id.Value);
            if (entity is null) return TaxonomyResult.Fail(TaxonomyError.NotFound);
        }

        if (request.ParentId is not null)
        {
            if (!topics.Any(t => t.Id == request.ParentId.Value))
                return TaxonomyResult.Fail(TaxonomyError.ParentNotFound);

            if (entity is not null)
            {
                var nodes = topics.Select(t => new TopicNode(t.Id, t.ParentId, t.Name, t.SortOrder)).ToList();
                if (!TopicTreeRules.CanMoveUnder(nodes, entity.Id, request.ParentId))
                    return TaxonomyResult.Fail(TaxonomyError.ParentInvalid);
            }
        }

        // نام در میان هم‌ردیف‌ها (همان والد) یکتا باشد؛ در والدهای مختلف تکرار اشکال ندارد
        var canonical = TaxonomyNameRules.Canonical(name);
        var currentId = entity?.Id;
        var duplicate = topics.Any(t =>
            t.ParentId == request.ParentId
            && t.Id != currentId
            && TaxonomyNameRules.Canonical(t.Name) == canonical);
        if (duplicate) return TaxonomyResult.Fail(TaxonomyError.NameDuplicate);

        var isNew = entity is null;
        if (entity is null)
        {
            entity = new Topic { Slug = SlugGenerator.Generate(name, topics.Select(t => t.Slug), SlugMaxLength) };
            db.Topics.Add(entity);
        }

        entity.ParentId = request.ParentId;
        entity.Name = name;
        entity.Icon = icon.Length == 0 ? null : icon;
        entity.SortOrder = request.SortOrder;
        entity.IsActive = request.IsActive;

        await db.SaveChangesAsync(cancellationToken);

        // مرحله‌ی ۱۲: مگامنو و فیلتر موضوع بلافاصله مقدار تازه را ببینند
        catalog?.Invalidate();

        logger.LogInformation("Topic {TopicId} {Action} by user {ActorId}", entity.Id, isNew ? "created" : "updated", actingUserId);
        return TaxonomyResult.Ok(entity.Id);
    }

    public async Task<TaxonomyResult> SetActiveAsync(int id, bool active, int actingUserId, CancellationToken cancellationToken = default)
    {
        var entity = await db.Topics.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (entity is null) return TaxonomyResult.Fail(TaxonomyError.NotFound);

        entity.IsActive = active;
        await db.SaveChangesAsync(cancellationToken);

        // مرحله‌ی ۱۲: مگامنو و فیلتر موضوع بلافاصله مقدار تازه را ببینند
        catalog?.Invalidate();

        logger.LogInformation("Topic {TopicId} {State} by user {ActorId}", id, active ? "activated" : "deactivated", actingUserId);
        return TaxonomyResult.Done;
    }

    public async Task<TaxonomyResult> DeleteAsync(int id, int actingUserId, CancellationToken cancellationToken = default)
    {
        var entity = await db.Topics.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (entity is null) return TaxonomyResult.Fail(TaxonomyError.NotFound);

        if (await db.Topics.AnyAsync(t => t.ParentId == id, cancellationToken))
            return TaxonomyResult.Fail(TaxonomyError.HasChildren);

        if (await db.ContentTopics.AnyAsync(c => c.TopicId == id, cancellationToken))
            return TaxonomyResult.Fail(TaxonomyError.InUse);

        db.Topics.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);

        // مرحله‌ی ۱۲: مگامنو و فیلتر موضوع بلافاصله مقدار تازه را ببینند
        catalog?.Invalidate();

        logger.LogInformation("Topic {TopicId} deleted by user {ActorId}", id, actingUserId);
        return TaxonomyResult.Done;
    }
}
