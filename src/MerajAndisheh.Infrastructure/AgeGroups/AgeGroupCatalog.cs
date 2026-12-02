using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MerajAndisheh.Infrastructure.AgeGroups;

/// <summary>
/// فهرست رده‌های سنی فعال، کوتاه‌مدت (۵ دقیقه) در حافظه. Singleton است؛ پس برای خواندن دیتابیس
/// خودش یک Scope می‌سازد. ویرایش رده در پنل <see cref="Invalidate"/> را صدا می‌زند تا تغییر همان لحظه اعمال شود.
/// </summary>
public sealed class AgeGroupCatalog(IServiceScopeFactory scopeFactory, IClock clock) : IAgeGroupCatalog
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private IReadOnlyList<AgeGroupOption>? _cached;
    private DateTime _expiresAtUtc;
    private int _version;

    public async Task<IReadOnlyList<AgeGroupOption>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = _cached;
        if (snapshot is not null && clock.UtcNow < _expiresAtUtc) return snapshot;

        await _gate.WaitAsync(cancellationToken);
        try
        {
            snapshot = _cached;
            if (snapshot is not null && clock.UtcNow < _expiresAtUtc) return snapshot;

            var versionBeforeLoad = Volatile.Read(ref _version);
            var loaded = await LoadAsync(cancellationToken);

            // اگر هنگام خواندن، ویرایشی رسیده باشد، این نتیجه ممکن است کهنه باشد؛ نگه‌داشته نمی‌شود.
            if (versionBeforeLoad == Volatile.Read(ref _version))
            {
                _cached = loaded;
                _expiresAtUtc = clock.UtcNow + Lifetime;
            }

            return loaded;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Invalidate()
    {
        Interlocked.Increment(ref _version);
        _cached = null;
    }

    private async Task<IReadOnlyList<AgeGroupOption>> LoadAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await db.AgeGroups
            .AsNoTracking()
            .Where(a => a.IsActive)
            .OrderBy(a => a.SortOrder)
            .ThenBy(a => a.Id)
            .Select(a => new AgeGroupOption(a.Id, a.Key, a.Name, a.MinAge, a.MaxAge, a.ThemeKey, a.SortOrder))
            .ToListAsync(cancellationToken);
    }
}
