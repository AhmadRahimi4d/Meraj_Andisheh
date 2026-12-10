namespace MerajAndisheh.Core.Domain.Entities;

/// <summary>یک اسلاید اسلایدر اصلی (بخش ۶.۶). تصویر با IFileStorage در محل عمومی ذخیره می‌شود.</summary>
public class HeroSlide
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Subtitle { get; set; }

    /// <summary>کلید تصویر عمومی (مثل public/2026/12/guid.jpg).</summary>
    public string ImageKey { get; set; } = string.Empty;

    /// <summary>مسیر داخلی (با «/» شروع می‌شود) یا نشانی کامل http/https.</summary>
    public string? LinkUrl { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; }

    /// <summary>
    /// قدیمی (پیش از چندرده‌ای‌شدن): فقط برای انتقال یک‌باره‌ی داده به AgeGroups است و هیچ‌جا خوانده نمی‌شود.
    /// DatabaseSeeder مقدارش را به AgeGroups می‌برد و خالی می‌کند. ستون عمداً حذف نشد (کد بی‌استفاده کامنت می‌شود، پاک نمی‌شود).
    /// </summary>
    public int? AgeGroupId { get; set; }

    /// <summary>رده‌های سنی هدف؛ خالی = برای همه‌ی رده‌ها.</summary>
    public List<HeroSlideAgeGroup> AgeGroups { get; set; } = [];
}
