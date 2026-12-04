using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>
/// حذف حساب کاربر (بخش ۶.۷، مرحله‌ی ۱۵): لایک، علاقه‌مندی و حساب پاک می‌شود (شمارنده‌ی لایک محتواها درست می‌شود)؛
/// رویدادهای آمار با UserId خالی می‌مانند. تأیید رمز یا نام را صفحه انجام می‌دهد، نه این سرویس.
/// </summary>
public interface IAccountDeletionService
{
    Task<AccountDeletionResult> DeleteAsync(int userId, CancellationToken cancellationToken = default);
}
