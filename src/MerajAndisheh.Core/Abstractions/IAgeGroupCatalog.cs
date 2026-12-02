using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>
/// فهرست رده‌های سنی فعال برای هر درخواست سایت. چون در هر صفحه لازم است، کوتاه‌مدت در حافظه نگه داشته می‌شود؛
/// با هر ویرایش رده در پنل، <see cref="Invalidate"/> صدا زده می‌شود تا تغییر همان لحظه اعمال شود.
/// </summary>
public interface IAgeGroupCatalog
{
    /// <summary>رده‌های فعال، به ترتیب SortOrder.</summary>
    Task<IReadOnlyList<AgeGroupOption>> GetActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>حافظه‌ی نگهداری‌شده را باطل می‌کند؛ خواندن بعدی از دیتابیس است.</summary>
    void Invalidate();
}
