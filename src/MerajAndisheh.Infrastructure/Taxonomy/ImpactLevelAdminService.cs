using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>
/// مدیریت سطوح «میزان اثرگذاری» (taxonomy.manage؛ پیش‌فرض: کم، متوسط، زیاد). نام یکتاست.
/// سطحی که محتوا از آن استفاده می‌کند حذف نمی‌شود.
/// </summary>
public sealed class ImpactLevelAdminService(AppDbContext db, ILogger<ImpactLevelAdminService> logger)
{
    public async Task<IReadOnlyList<ImpactLevelRow>> ListAsync(CancellationToken cancellationToken = default)
    {
        var levels = await db.ImpactLevels
            .AsNoTracking()
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Id)
            .Select(i => new { i.Id, i.Name, i.SortOrder })
            .ToListAsync(cancellationToken);

        var counts = await db.ContentItems
            .Where(c => c.ImpactLevelId != null)
            .GroupBy(c => c.ImpactLevelId!.Value)
            .Select(g => new { LevelId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.LevelId, x => x.Count, cancellationToken);

        return levels.Select(i => new ImpactLevelRow(i.Id, i.Name, i.SortOrder, counts.GetValueOrDefault(i.Id))).ToList();
    }

    public async Task<ImpactLevelRow?> GetAsync(int id, CancellationToken cancellationToken = default)
        => (await ListAsync(cancellationToken)).FirstOrDefault(i => i.Id == id);

    public async Task<TaxonomyResult> SaveAsync(ImpactLevelSaveRequest request, int actingUserId, CancellationToken cancellationToken = default)
    {
        var name = TaxonomyNameRules.Clean(request.Name);

        var nameError = TaxonomyNameRules.ValidateName(name, TaxonomyNameRules.ImpactLevelNameMaxLength);
        if (nameError is not null)
        {
            return TaxonomyResult.Fail(nameError.Value,
                nameError == TaxonomyError.NameTooLong ? TaxonomyNameRules.ImpactLevelNameMaxLength : null);
        }

        if (!TaxonomyNameRules.IsValidSortOrder(request.SortOrder))
            return TaxonomyResult.Fail(TaxonomyError.SortOrderInvalid);

        var levels = await db.ImpactLevels.ToListAsync(cancellationToken);

        ImpactLevel? entity = null;
        if (request.Id is not null)
        {
            entity = levels.FirstOrDefault(i => i.Id == request.Id.Value);
            if (entity is null) return TaxonomyResult.Fail(TaxonomyError.NotFound);
        }

        var canonical = TaxonomyNameRules.Canonical(name);
        var currentId = entity?.Id;
        if (levels.Any(i => i.Id != currentId && TaxonomyNameRules.Canonical(i.Name) == canonical))
            return TaxonomyResult.Fail(TaxonomyError.NameDuplicate);

        var isNew = entity is null;
        if (entity is null)
        {
            entity = new ImpactLevel();
            db.ImpactLevels.Add(entity);
        }

        entity.Name = name;
        entity.SortOrder = request.SortOrder;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Impact level {LevelId} {Action} by user {ActorId}", entity.Id, isNew ? "created" : "updated", actingUserId);
        return TaxonomyResult.Ok(entity.Id);
    }

    public async Task<TaxonomyResult> DeleteAsync(int id, int actingUserId, CancellationToken cancellationToken = default)
    {
        var entity = await db.ImpactLevels.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (entity is null) return TaxonomyResult.Fail(TaxonomyError.NotFound);

        if (await db.ContentItems.AnyAsync(c => c.ImpactLevelId == id, cancellationToken))
            return TaxonomyResult.Fail(TaxonomyError.InUse);

        db.ImpactLevels.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Impact level {LevelId} deleted by user {ActorId}", id, actingUserId);
        return TaxonomyResult.Done;
    }
}
