using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Tests;

/// <summary>سقف حجم دست‌ساز برای تست آپلود (بدون دیتابیس).</summary>
public sealed class FakeUploadLimitsProvider(UploadLimits limits) : IUploadLimitsProvider
{
    public Task<UploadLimits> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(limits);
}
