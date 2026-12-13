using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>آمار پایه‌ی داشبورد (مرحله‌ی ۱۹) از ViewEvent و DownloadEvent. فقط بازدیدهای شمرده‌شده (قاعده‌ی ۳۰ دقیقه) حساب می‌شود.</summary>
public interface IDashboardService
{
    /// <summary>خلاصه، جدول روزانه و هفتگی و ۱۰ محتوای پربازدید و پردانلود در بازه‌ی داده‌شده.</summary>
    Task<DashboardData> GetAsync(DashboardRange range, CancellationToken cancellationToken = default);
}
