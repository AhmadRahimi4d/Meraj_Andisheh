using System.Text.RegularExpressions;
using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Home;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.StaticPages;

/// <summary>
/// مدیریت صفحه‌های ثابت (layout.manage، مرحله‌ی ۱۸). متن همیشه پیش از ذخیره با IContentHtmlSanitizer پاک‌سازی می‌شود
/// (اسکریپت و مانند آن برداشته می‌شود). نشانی (slug) یکتاست؛ حذف واقعی است.
/// </summary>
public sealed class StaticPageAdminService(AppDbContext db, IContentHtmlSanitizer sanitizer, ILogger<StaticPageAdminService> logger)
{
    private static readonly Regex Tags = new("<[^>]*>", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public async Task<IReadOnlyList<StaticPageRow>> ListAsync(CancellationToken cancellationToken = default)
        => await db.StaticPages
            .AsNoTracking()
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Id)
            .Select(p => new StaticPageRow(p.Id, p.Slug, p.Title, p.ShowInFooter, p.SortOrder))
            .ToListAsync(cancellationToken);

    public async Task<StaticPageEdit?> GetAsync(int id, CancellationToken cancellationToken = default)
        => await db.StaticPages
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new StaticPageEdit(p.Id, p.Slug, p.Title, p.Body, p.ShowInFooter))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<HomeResult> SaveAsync(StaticPageSaveRequest request, int actingUserId, CancellationToken cancellationToken = default)
    {
        var slug = StaticPageRules.CleanSlug(request.Slug);
        if (slug.Length == 0) return HomeResult.Fail(HomeError.SlugRequired);
        if (!StaticPageRules.IsValidSlug(slug)) return HomeResult.Fail(HomeError.SlugInvalid, StaticPageRules.SlugMaxLength);

        var title = TaxonomyNameRules.Clean(request.Title);
        if (title.Length == 0) return HomeResult.Fail(HomeError.TitleRequired);
        if (title.Length > StaticPageRules.TitleMaxLength) return HomeResult.Fail(HomeError.TitleTooLong, StaticPageRules.TitleMaxLength);

        var body = sanitizer.Sanitize(request.Body).Trim();
        if (Tags.Replace(body, string.Empty).Trim().Length == 0) return HomeResult.Fail(HomeError.BodyRequired);
        if (body.Length > StaticPageRules.BodyMaxLength) return HomeResult.Fail(HomeError.BodyTooLong, StaticPageRules.BodyMaxLength);

        var excludedId = request.Id ?? 0;
        if (await db.StaticPages.AnyAsync(p => p.Slug == slug && p.Id != excludedId, cancellationToken))
            return HomeResult.Fail(HomeError.SlugDuplicate);

        StaticPage? entity = null;
        if (request.Id is not null)
        {
            entity = await db.StaticPages.FirstOrDefaultAsync(p => p.Id == request.Id.Value, cancellationToken);
            if (entity is null) return HomeResult.Fail(HomeError.NotFound);
        }

        var isNew = entity is null;
        if (entity is null)
        {
            var last = await db.StaticPages.MaxAsync(p => (int?)p.SortOrder, cancellationToken) ?? 0;
            entity = new StaticPage { SortOrder = last + 1 };
            db.StaticPages.Add(entity);
        }

        entity.Slug = slug;
        entity.Title = title;
        entity.Body = body;
        entity.ShowInFooter = request.ShowInFooter;

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Static page {PageId} {Action} by user {ActorId}", entity.Id, isNew ? "created" : "updated", actingUserId);
        return HomeResult.Ok(entity.Id);
    }

    /// <summary>direction منفی ← یک جا بالاتر؛ مثبت ← یک جا پایین‌تر. جابه‌جایی ناممکن بی‌اثر و موفق است.</summary>
    public async Task<HomeResult> MoveAsync(int id, int direction, CancellationToken cancellationToken = default)
    {
        var ordered = await db.StaticPages.OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync(cancellationToken);
        if (!ordered.Any(p => p.Id == id)) return HomeResult.Fail(HomeError.NotFound);

        var newOrder = ReorderRules.Move(ordered.Select(p => p.Id).ToList(), id, direction);
        if (newOrder is null) return HomeResult.Done;

        var byId = ordered.ToDictionary(p => p.Id);
        for (var i = 0; i < newOrder.Count; i++) byId[newOrder[i]].SortOrder = i + 1;

        await db.SaveChangesAsync(cancellationToken);
        return HomeResult.Done;
    }

    public async Task<HomeResult> DeleteAsync(int id, int actingUserId, CancellationToken cancellationToken = default)
    {
        var entity = await db.StaticPages.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (entity is null) return HomeResult.Fail(HomeError.NotFound);

        db.StaticPages.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Static page {PageId} deleted by user {ActorId}", id, actingUserId);
        return HomeResult.Done;
    }
}
