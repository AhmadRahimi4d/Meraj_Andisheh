using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Domain.Entities;

/// <summary>
/// درخواست محتوای یک کاربر ثبت‌نام‌شده (بخش ۳.۱۳ و ۶.۴). فقط خود کاربر درخواست‌هایش را می‌بیند.
/// با حذف حساب، UserId خالی می‌شود و درخواست می‌ماند (AccountDeletionService؛ کلید خارجی Restrict است).
/// LinkedContentId فقط وقتی معنی دارد که وضعیت «انجام‌شده» باشد.
/// </summary>
public class ContentRequest
{
    public int Id { get; set; }

    public int? UserId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>لینک پیشنهادی کاربر (اختیاری؛ فقط http یا https).</summary>
    public string? Link { get; set; }

    public ContentRequestStatus Status { get; set; }

    /// <summary>یادداشت مدیر؛ برای کاربر هم نمایش داده می‌شود (مثلاً علت رد).</summary>
    public string? AdminNote { get; set; }

    /// <summary>محتوای منتشرشده‌ای که این درخواست را برآورده کرده.</summary>
    public int? LinkedContentId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
