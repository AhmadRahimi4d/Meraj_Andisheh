using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>
/// درخت موضوعات فعال، کوتاه‌مدت (۵ دقیقه) در حافظه. Singleton است؛ پس برای خواندن دیتابیس خودش Scope می‌سازد.
/// ویرایش موضوع در پنل <see cref="Invalidate"/> را صدا می‌زند تا مگامنو و فیلتر همان لحظه به‌روز شوند.
/// </summary>
public sealed class TopicCatalog(IServiceScopeFactory scopeFactory, IClock clock) : ITopicCatalog
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private TopicTree? _cached;
    private DateTime _expiresAtUtc;
    private int _version;

    public async Task<TopicTree> GetTreeAsync(CancellationToken cancellationToken = default)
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

            // اگر هنگام خواندن ویرایشی رسیده باشد، این نتیجه ممکن است کهنه باشد؛ نگه‌داشته نمی‌شود.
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

    private async Task<TopicTree> LoadAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var rows = await db.Topics
            .AsNoTracking()
            .Select(t => new { t.Id, t.ParentId, t.Name, t.SortOrder, t.IsActive })
            .ToListAsync(cancellationToken);

        var nodes = rows.Select(r => new TopicNode(r.Id, r.ParentId, r.Name, r.SortOrder)).ToList();
        var inactive = rows.Where(r => !r.IsActive).Select(r => r.Id).ToList();

        return TopicTree.Build(nodes, inactive);
    }
}
