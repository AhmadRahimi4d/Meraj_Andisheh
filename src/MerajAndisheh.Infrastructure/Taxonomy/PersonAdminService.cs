using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>
/// مدیریت شخصیت‌ها (taxonomy.manage). عکس شخصیت با FileUploadService مرحله‌ی ۷ در محل «عمومی» ذخیره می‌شود
/// (فقط تصویر، پس از /media نمایش داده می‌شود). هنگام تعویض یا حذف عکس، فایل قدیمی هم پاک می‌شود.
/// شخصیتی که به محتوا وصل است حذف نمی‌شود. نام شخصیت‌ها تکراری هم می‌تواند باشد (دو نفر هم‌نام)؛ نشانی (slug) یکتاست.
/// </summary>
public sealed class PersonAdminService(
    AppDbContext db,
    FileUploadService uploads,
    IFileStorage storage,
    ILogger<PersonAdminService> logger)
{
    private const int MaxPageSize = 100;
    private const int SlugMaxLength = 150; // هم‌اندازه‌ی ستون Person.Slug

    public async Task<PagedResult<PersonRow>> SearchAsync(string? query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        IQueryable<Person> people = db.People.AsNoTracking();

        var term = TaxonomyNameRules.Clean(query);
        if (term.Length > 0) people = people.Where(p => p.Name.Contains(term));

        var total = await people.CountAsync(cancellationToken);

        var items = await people
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new { p.Id, p.Name, p.Slug, p.Bio, p.PhotoKey })
            .ToListAsync(cancellationToken);

        var ids = items.Select(p => p.Id).ToList();
        var counts = await db.ContentPeople
            .Where(c => ids.Contains(c.PersonId))
            .GroupBy(c => c.PersonId)
            .Select(g => new { PersonId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.PersonId, x => x.Count, cancellationToken);

        var rows = items
            .Select(p => new PersonRow(p.Id, p.Name, p.Slug, p.Bio, StorageKeyRules.PublicUrlFor(p.PhotoKey), counts.GetValueOrDefault(p.Id)))
            .ToList();

        return new PagedResult<PersonRow>(rows, page, pageSize, total);
    }

    public async Task<PersonRow?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var person = await db.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (person is null) return null;

        var count = await db.ContentPeople.CountAsync(c => c.PersonId == id, cancellationToken);
        return new PersonRow(person.Id, person.Name, person.Slug, person.Bio, StorageKeyRules.PublicUrlFor(person.PhotoKey), count);
    }

    public async Task<TaxonomyResult> SaveAsync(PersonSaveRequest request, int actingUserId, CancellationToken cancellationToken = default)
    {
        var name = TaxonomyNameRules.Clean(request.Name);

        var nameError = TaxonomyNameRules.ValidateName(name, TaxonomyNameRules.PersonNameMaxLength);
        if (nameError is not null)
        {
            return TaxonomyResult.Fail(nameError.Value,
                nameError == TaxonomyError.NameTooLong ? TaxonomyNameRules.PersonNameMaxLength : null);
        }

        // توضیح می‌تواند چند خطی باشد؛ فقط دورش پاک می‌شود
        var bio = request.Bio?.Trim() ?? string.Empty;
        if (bio.Length > TaxonomyNameRules.PersonBioMaxLength)
            return TaxonomyResult.Fail(TaxonomyError.BioTooLong, TaxonomyNameRules.PersonBioMaxLength);

        Person? entity = null;
        if (request.Id is not null)
        {
            entity = await db.People.FirstOrDefaultAsync(p => p.Id == request.Id.Value, cancellationToken);
            if (entity is null) return TaxonomyResult.Fail(TaxonomyError.NotFound);
        }

        // عکس فقط بعد از درست بودن بقیه‌ی فیلدها ذخیره می‌شود تا فایل بی‌صاحب نماند
        string? newPhotoKey = null;
        if (request.Photo is not null)
        {
            var upload = await uploads.UploadAsync(request.Photo, request.PhotoFileName, StorageArea.Public, cancellationToken);
            if (!upload.Succeeded) return TaxonomyResult.PhotoFail(upload.Error!.Value, upload.LimitMb);

            newPhotoKey = upload.File!.Key;
        }

        var isNew = entity is null;
        var oldPhotoKey = entity?.PhotoKey;

        if (entity is null)
        {
            var slugs = await db.People.Select(p => p.Slug).ToListAsync(cancellationToken);
            entity = new Person { Slug = SlugGenerator.Generate(name, slugs, SlugMaxLength) };
            db.People.Add(entity);
        }

        entity.Name = name;
        entity.Bio = bio.Length == 0 ? null : bio;

        if (newPhotoKey is not null) entity.PhotoKey = newPhotoKey;
        else if (request.RemovePhoto) entity.PhotoKey = null;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            if (newPhotoKey is not null) await TryDeleteFileAsync(newPhotoKey);
            throw;
        }

        if (oldPhotoKey is not null && oldPhotoKey != entity.PhotoKey) await TryDeleteFileAsync(oldPhotoKey);

        logger.LogInformation("Person {PersonId} {Action} by user {ActorId}", entity.Id, isNew ? "created" : "updated", actingUserId);
        return TaxonomyResult.Ok(entity.Id);
    }

    public async Task<TaxonomyResult> DeleteAsync(int id, int actingUserId, CancellationToken cancellationToken = default)
    {
        var entity = await db.People.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (entity is null) return TaxonomyResult.Fail(TaxonomyError.NotFound);

        if (await db.ContentPeople.AnyAsync(c => c.PersonId == id, cancellationToken))
            return TaxonomyResult.Fail(TaxonomyError.InUse);

        var photoKey = entity.PhotoKey;

        db.People.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);

        if (photoKey is not null) await TryDeleteFileAsync(photoKey);

        logger.LogInformation("Person {PersonId} deleted by user {ActorId}", id, actingUserId);
        return TaxonomyResult.Done;
    }

    /// <summary>پاک‌کردن فایل بهترین‌تلاش است: خطای دیسک نباید عملیات اصلی (که در دیتابیس انجام شده) را خراب کند.</summary>
    private async Task TryDeleteFileAsync(string key)
    {
        try
        {
            await storage.DeleteAsync(key);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            logger.LogWarning(ex, "Could not delete stored file {Key}", key);
        }
    }
}
