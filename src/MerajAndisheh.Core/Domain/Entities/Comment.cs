using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Domain.Entities;

/// <summary>
/// نظر یک کاربر ثبت‌نام‌شده زیر یک محتوا (بخش ۳.۱۲ و ۶.۴). با حذف حساب، UserId خالی می‌شود و نظر با نام «کاربر حذف‌شده» می‌ماند (بخش ۶.۷).
/// AuthorAgeGroupId عکس لحظه‌ی ثبت از رده‌ی سنیِ پروفایل نویسنده است؛ اگر کودک بوده، نظر پیش از انتشار تأیید مدیر می‌خواهد.
/// </summary>
public class Comment
{
    public int Id { get; set; }

    public int ContentId { get; set; }

    public int? UserId { get; set; }

    public string Body { get; set; } = string.Empty;

    public CommentStatus Status { get; set; }

    public int? AuthorAgeGroupId { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>آخرین مدیری که تأیید یا پنهان کرد (بدون کلید خارجی؛ فقط برای ثبت).</summary>
    public int? ModeratedById { get; set; }

    public DateTime? ModeratedAt { get; set; }
}
