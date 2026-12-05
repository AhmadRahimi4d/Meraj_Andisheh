using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>نظرات زیر محتوا (مرحله‌ی ۱۶): فهرست، ثبت و گزارش. فقط کاربر ثبت‌نام‌شده.</summary>
public interface ICommentService
{
    /// <summary>حداکثر طول نظر از تنظیمات سایت (Comments.MaxLength؛ پیش‌فرض ۱۰۰۰).</summary>
    Task<int> GetMaxLengthAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// نظرهای نمایشی یک محتوا، قدیمی‌ترین اول: همه‌ی منتشرشده‌ها + نظرهای در انتظارِ خود بیننده؛
    /// برای مدیر نظارت همه‌ی نظرهای در انتظار هم. پنهان‌شده‌ها هرگز.
    /// </summary>
    Task<IReadOnlyList<CommentView>> GetForContentAsync(int contentId, int? viewerUserId, bool viewerIsModerator, CancellationToken cancellationToken = default);

    /// <summary>
    /// ثبت نظر زیر محتوایی که با این نشانی منتشرشده و برای رده‌ی سنی بیننده مجاز است. «کودک بودن» از رده‌ی سنی
    /// پروفایل نویسنده در همین لحظه تعیین و در نظر ذخیره می‌شود.
    /// </summary>
    Task<CommentPostResult> PostAsync(int userId, string slug, string? body, AgeGroupOption viewerAgeGroup, CancellationToken cancellationToken = default);

    /// <summary>
    /// گزارش یک نظر منتشرشده (نه نظر خود کاربر). هر کاربر برای هر نظر یک گزارش دارد؛ تکراری بی‌صدا نادیده می‌ماند.
    /// false اگر نظر موجود/منتشرشده نباشد یا دلیل بیش از حد بلند باشد.
    /// </summary>
    Task<bool> ReportAsync(int userId, int commentId, string? reason, CancellationToken cancellationToken = default);
}
