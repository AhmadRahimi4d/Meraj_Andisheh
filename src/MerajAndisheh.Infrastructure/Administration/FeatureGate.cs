using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Administration;

/// <summary>
/// وضعیت ماژول‌های اختیاری برای اجبار در صفحه‌ها و منو. جدول کوچک است؛ یک بار در هر درخواست خوانده و نگه داشته می‌شود.
/// ردیف ناموجود یعنی خاموش (همان قاعده‌ی FeatureFlagService).
/// </summary>
public sealed class FeatureGate(AppDbContext db) : IFeatureGate
{
    private IReadOnlySet<string>? _enabled;

    public async Task<bool> IsEnabledAsync(string key, CancellationToken cancellationToken = default)
        => (await GetEnabledAsync(cancellationToken)).Contains(key);

    public async Task<IReadOnlySet<string>> GetEnabledAsync(CancellationToken cancellationToken = default)
    {
        if (_enabled is not null) return _enabled;

        var keys = await db.FeatureFlags
            .AsNoTracking()
            .Where(f => f.IsEnabled)
            .Select(f => f.Key)
            .ToListAsync(cancellationToken);

        _enabled = keys.ToHashSet(StringComparer.Ordinal);
        return _enabled;
    }
}
