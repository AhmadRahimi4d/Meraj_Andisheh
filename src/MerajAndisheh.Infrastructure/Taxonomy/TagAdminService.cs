using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>
/// مدیریت برچسب‌های آزاد (taxonomy.manage). نام برچسب یکتاست (با «شکل استاندارد»: «کتاب» و «كتاب» یکی‌اند).
/// برچسبی که به محتوا وصل است حذف نمی‌شود.
/// </summary>
public sealed class TagAdminService(AppDbContext db, ILogger<TagAdminService> logger)
{
    private const int MaxPageSize = 100;
    private const int SlugMaxLength = 100; // هم‌اندازه‌ی ستون Tag.Slug

    public async Task<PagedResult<TagRow>> SearchAsync(string? query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        IQueryable<Tag> tags = db.Tags.AsNoTracking();

        var term = TaxonomyNameRules.Clean(query);
        if (term.Length > 0) tags = tags.Where(t => t.Name.Contains(term));

        var total = await tags.CountAsync(cancellationToken);

        var items = await tags
            .OrderBy(t => t.Name)
            .ThenBy(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new { t.Id, t.Name, t.Slug })
            .ToListAsync(cancellationToken);

        var ids = items.Select(t => t.Id).ToList();
        var counts = await db.ContentTags
            .Where(c => ids.Contains(c.TagId))
            .GroupBy(c => c.TagId)
            .Select(g => new { TagId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);

        var rows = items.Select(t => new TagRow(t.Id, t.Name, t.Slug, counts.GetValueOrDefault(t.Id))).ToList();
        return new PagedResult<TagRow>(rows, page, pageSize, total);
    }

    public async Task<TagRow?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var tag = await db.Tags.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (tag is null) return null;

        var count = await db.ContentTags.CountAsync(c => c.TagId == id, cancellationToken);
        return new TagRow(tag.Id, tag.Name, tag.Slug, count);
    }

    public async Task<TaxonomyResult> SaveAsync(TagSaveRequest request, int actingUserId, CancellationToken cancellationToken = default)
    {
        var name = TaxonomyNameRules.Clean(request.Name);

        var nameError = TaxonomyNameRules.ValidateName(name, TaxonomyNameRules.TagNameMaxLength);
        if (nameError is not null)
        {
            return TaxonomyResult.Fail(nameError.Value,
                nameError == TaxonomyError.NameTooLong ? TaxonomyNameRules.TagNameMaxLength : null);
        }

        var existing = await db.Tags.ToListAsync(cancellationToken);

        Tag? entity = null;
        if (request.Id is not null)
        {
            entity = existing.FirstOrDefault(t => t.Id == request.Id.Value);
            if (entity is null) return TaxonomyResult.Fail(TaxonomyError.NotFound);
        }

        var canonical = TaxonomyNameRules.Canonical(name);
        var currentId = entity?.Id;
        if (existing.Any(t => t.Id != currentId && TaxonomyNameRules.Canonical(t.Name) == canonical))
            return TaxonomyResult.Fail(TaxonomyError.NameDuplicate);

        var isNew = entity is null;
        if (entity is null)
        {
            entity = new Tag { Slug = SlugGenerator.Generate(name, existing.Select(t => t.Slug), SlugMaxLength) };
            db.Tags.Add(entity);
        }

        entity.Name = name;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Tag {TagId} {Action} by user {ActorId}", entity.Id, isNew ? "created" : "updated", actingUserId);
        return TaxonomyResult.Ok(entity.Id);
    }

    public async Task<TaxonomyResult> DeleteAsync(int id, int actingUserId, CancellationToken cancellationToken = default)
    {
        var entity = await db.Tags.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (entity is null) return TaxonomyResult.Fail(TaxonomyError.NotFound);

        if (await db.ContentTags.AnyAsync(c => c.TagId == id, cancellationToken))
            return TaxonomyResult.Fail(TaxonomyError.InUse);

        db.Tags.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Tag {TagId} deleted by user {ActorId}", id, actingUserId);
        return TaxonomyResult.Done;
    }
}
