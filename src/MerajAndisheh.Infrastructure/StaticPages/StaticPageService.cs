using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.StaticPages;

/// <summary>صفحه‌های ثابت برای بخش عمومی (مرحله‌ی ۱۸): لینک‌های فوتر و نمایش /p/{slug}.</summary>
public sealed class StaticPageService(AppDbContext db) : IStaticPageService
{
    public async Task<IReadOnlyList<StaticPageLink>> GetFooterLinksAsync(CancellationToken cancellationToken = default)
        => await db.StaticPages
            .AsNoTracking()
            .Where(p => p.ShowInFooter)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Id)
            .Select(p => new StaticPageLink(p.Slug, p.Title))
            .ToListAsync(cancellationToken);

    public async Task<StaticPageView?> GetBySlugAsync(string? slug, CancellationToken cancellationToken = default)
    {
        var clean = StaticPageRules.CleanSlug(slug);
        if (!StaticPageRules.IsValidSlug(clean)) return null;

        return await db.StaticPages
            .AsNoTracking()
            .Where(p => p.Slug == clean)
            .Select(p => new StaticPageView(p.Slug, p.Title, p.Body))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
