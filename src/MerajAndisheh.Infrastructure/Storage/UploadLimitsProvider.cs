using System.Globalization;
using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Infrastructure.Storage;

/// <summary>
/// سقف حجم آپلود را از SiteSetting می‌خواند (Upload.MaxVideoMb و Upload.MaxOtherMb)؛
/// تغییر در پنل تنظیمات از آپلود بعدی اعمال می‌شود. اگر ردیف یا مقدار معتبر نبود، پیش‌فرض (۵۰۰ و ۱۰۰).
/// </summary>
public sealed class UploadLimitsProvider(AppDbContext db) : IUploadLimitsProvider
{
    public async Task<UploadLimits> GetAsync(CancellationToken cancellationToken = default)
    {
        string[] keys = [SiteSettingKeys.UploadMaxVideoMb, SiteSettingKeys.UploadMaxOtherMb];

        var stored = await db.SiteSettings
            .AsNoTracking()
            .Where(s => keys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        return new UploadLimits(
            Read(stored, SiteSettingKeys.UploadMaxVideoMb, UploadLimits.DefaultMaxVideoMb),
            Read(stored, SiteSettingKeys.UploadMaxOtherMb, UploadLimits.DefaultMaxOtherMb));
    }

    private static int Read(Dictionary<string, string> stored, string key, int fallback)
        => stored.TryGetValue(key, out var raw)
           && int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
           && value > 0
            ? value
            : fallback;
}
