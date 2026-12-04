using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>لایک و علاقه‌مندی (مرحله‌ی ۱۵). فقط کاربر ثبت‌نام‌شده؛ فقط روی محتوای منتشرشده‌ی مجاز برای رده‌ی سنی.</summary>
public interface IContentReactionService
{
    /// <summary>وضعیت برای صفحه‌ی محتوا. userId خالی (ورودنکرده) ← فقط شمارنده.</summary>
    Task<ReactionState> GetStateAsync(int? userId, int contentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// لایک را عوض می‌کند (روشن ← خاموش و برعکس) و شمارنده را از روی جدول لایک‌ها درست می‌کند.
    /// null اگر محتوا (با این نشانی) منتشرشده و مجاز برای رده‌ی سنی نباشد.
    /// </summary>
    Task<LikeToggleResult?> ToggleLikeAsync(int userId, string slug, AgeGroupOption ageGroup, CancellationToken cancellationToken = default);

    /// <summary>علاقه‌مندی را عوض می‌کند؛ نتیجه وضعیت تازه است (true = نشان‌شده). null اگر محتوا مجاز نباشد.</summary>
    Task<bool?> ToggleBookmarkAsync(int userId, string slug, AgeGroupOption ageGroup, CancellationToken cancellationToken = default);

    /// <summary>علاقه‌مندی را برمی‌دارد (برای دکمه‌ی «حذف» در پروفایل؛ هرگز اضافه نمی‌کند).</summary>
    Task RemoveBookmarkAsync(int userId, int contentId, CancellationToken cancellationToken = default);

    /// <summary>علاقه‌مندی‌های کاربر، تازه‌ترین اول؛ فقط محتوای منتشرشده‌ی مجاز برای رده‌ی سنی.</summary>
    Task<IReadOnlyList<ContentCardRow>> GetBookmarksAsync(int userId, AgeGroupOption ageGroup, int take, CancellationToken cancellationToken = default);
}
