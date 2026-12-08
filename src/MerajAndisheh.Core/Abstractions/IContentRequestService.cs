using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>درخواست محتوا برای کاربر ثبت‌نام‌شده (مرحله‌ی ۱۷): ثبت و پیگیری. فقط درخواست‌های خود کاربر.</summary>
public interface IContentRequestService
{
    /// <summary>درخواست‌های این کاربر، جدیدترین اول. لینک محتوای انجام‌شده طبق رده‌ی سنی بیننده فیلتر می‌شود.</summary>
    Task<IReadOnlyList<MyContentRequestView>> GetMineAsync(int userId, AgeGroupOption viewerAgeGroup, CancellationToken cancellationToken = default);

    /// <summary>تعداد درخواست‌های باز (ثبت‌شده یا در حال انجام) این کاربر.</summary>
    Task<int> CountOpenAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>ثبت درخواست تازه با قواعد ۳.۱۳ (فیلدها، لینک http/https و سقف ۳ درخواست باز).</summary>
    Task<ContentRequestSubmitResult> SubmitAsync(int userId, string? title, string? description, string? link, CancellationToken cancellationToken = default);
}
