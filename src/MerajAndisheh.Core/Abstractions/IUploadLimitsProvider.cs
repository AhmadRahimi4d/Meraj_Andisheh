using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>سقف حجم آپلود فعلی (از تنظیمات سایت؛ تغییر آن در پنل بلافاصله اعمال می‌شود).</summary>
public interface IUploadLimitsProvider
{
    Task<UploadLimits> GetAsync(CancellationToken cancellationToken = default);
}
