using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>تاریخچه‌ی دانلود فایل‌های یک کاربر برای پروفایل (مرحله‌ی ۱۵)؛ فقط خود کاربر.</summary>
public interface IDownloadHistoryService
{
    Task<IReadOnlyList<DownloadHistoryRow>> GetAsync(int userId, AgeGroupOption ageGroup, int take, CancellationToken cancellationToken = default);
}
