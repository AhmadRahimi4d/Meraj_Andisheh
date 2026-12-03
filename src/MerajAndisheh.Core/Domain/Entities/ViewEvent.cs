namespace MerajAndisheh.Core.Domain.Entities;

/// <summary>
/// یک بازدید از صفحه‌ی یک محتوا (بخش ۶.۵ سند). همه‌ی بازدیدها (جز ربات‌ها) ثبت می‌شوند؛
/// فقط بازدیدی که طبق قاعده‌ی ۳۰ دقیقه (بخش ۳.۹) «شمرده‌شده» است، IsCounted = true دارد و ViewCount محتوا را زیاد می‌کند.
/// داده‌ی آمار و شخصی‌سازی (مراحل ۱۹، ۲۰ و ۲۷) از همین جدول ساخته می‌شود.
/// </summary>
public class ViewEvent
{
    public long Id { get; set; }

    public int ContentId { get; set; }

    /// <summary>کاربر واردشده؛ برای بازدیدکننده‌ی ورودنکرده و پس از حذف حساب خالی است.</summary>
    public int? UserId { get; set; }

    /// <summary>شناسه‌ی تصادفی کوکی ma_vid.</summary>
    public Guid VisitorId { get; set; }

    /// <summary>رده‌ی سنی مؤثر در لحظه‌ی بازدید (خالی اگر هنوز انتخاب‌نشده و رده‌ای وجود نداشته باشد).</summary>
    public int? AgeGroupId { get; set; }

    /// <summary>موضوع ریشه‌ی اولین موضوع محتوا (به ترتیب درخت) در لحظه‌ی بازدید.</summary>
    public int? PrimaryTopicId { get; set; }

    public DateTime OccurredAt { get; set; }

    /// <summary>آیا طبق قاعده‌ی ۳۰ دقیقه شمرده شده است؟</summary>
    public bool IsCounted { get; set; }
}
