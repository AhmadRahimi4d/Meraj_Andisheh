using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>
/// ویرایش رده‌های سنی (taxonomy.manage؛ بخش ۳.۱): نام، بازه‌ی سنی، تم، ترتیب و فعال/غیرفعال.
/// تغییر در همان لحظه در دیتابیس اعمال می‌شود و (مرحله‌ی ۱۱) فهرست رده‌های نگهداری‌شده‌ی سایت باطل می‌شود. بازه‌ها هم‌پوشانی ندارند و دست‌کم یک رده باید فعال بماند.
/// </summary>
public sealed class AgeGroupAdminService(AppDbContext db, ILogger<AgeGroupAdminService> logger, IAgeGroupCatalog? catalog = null)
{
    public async Task<IReadOnlyList<AgeGroupRow>> ListAsync(CancellationToken cancellationToken = default)
        => await db.AgeGroups
            .AsNoTracking()
            .OrderBy(a => a.SortOrder)
            .ThenBy(a => a.Id)
            .Select(a => new AgeGroupRow(a.Id, a.Key, a.Name, a.MinAge, a.MaxAge, a.ThemeKey, a.SortOrder, a.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<AgeGroupRow?> GetAsync(int id, CancellationToken cancellationToken = default)
        => (await ListAsync(cancellationToken)).FirstOrDefault(a => a.Id == id);

    public async Task<TaxonomyResult> SaveAsync(AgeGroupSaveRequest request, int actingUserId, CancellationToken cancellationToken = default)
    {
        var groups = await db.AgeGroups.ToListAsync(cancellationToken);

        var entity = groups.FirstOrDefault(a => a.Id == request.Id);
        if (entity is null) return TaxonomyResult.Fail(TaxonomyError.NotFound);

        var name = TaxonomyNameRules.Clean(request.Name);
        var nameError = TaxonomyNameRules.ValidateName(name, TaxonomyNameRules.AgeGroupNameMaxLength);
        if (nameError is not null)
        {
            return TaxonomyResult.Fail(nameError.Value,
                nameError == TaxonomyError.NameTooLong ? TaxonomyNameRules.AgeGroupNameMaxLength : null);
        }

        if (!ThemeCatalog.IsValid(request.ThemeKey)) return TaxonomyResult.Fail(TaxonomyError.ThemeInvalid);

        if (!TaxonomyNameRules.IsValidSortOrder(request.SortOrder))
            return TaxonomyResult.Fail(TaxonomyError.SortOrderInvalid);

        var ranges = groups.Select(a => new AgeRange(a.Id, a.MinAge, a.MaxAge)).ToList();
        var rangeError = AgeRangeRules.Validate(entity.Id, request.MinAge, request.MaxAge, ranges);
        if (rangeError is not null) return TaxonomyResult.Fail(rangeError.Value);

        // خاموش‌کردن آخرین رده‌ی فعال، دروازه‌ی سن را بی‌گزینه می‌کند
        if (!request.IsActive && entity.IsActive && !groups.Any(a => a.Id != entity.Id && a.IsActive))
            return TaxonomyResult.Fail(TaxonomyError.LastActiveAgeGroup);

        entity.Name = name;
        entity.MinAge = request.MinAge;
        entity.MaxAge = request.MaxAge;
        entity.ThemeKey = ThemeCatalog.Normalize(request.ThemeKey);
        entity.SortOrder = request.SortOrder;
        entity.IsActive = request.IsActive;

        await db.SaveChangesAsync(cancellationToken);

        // مرحله‌ی ۱۱: دروازه‌ی سن، تم و قواعد محتوا بلافاصله مقدار تازه را ببینند
        catalog?.Invalidate();

        logger.LogInformation("Age group {AgeGroupId} ({Key}) updated by user {ActorId}", entity.Id, entity.Key, actingUserId);
        return TaxonomyResult.Ok(entity.Id);
    }
}
