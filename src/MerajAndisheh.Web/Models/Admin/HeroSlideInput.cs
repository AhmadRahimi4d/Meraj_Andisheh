namespace MerajAndisheh.Web.Models.Admin;

/// <summary>فرم اسلاید اصلی (ساخت و ویرایش)؛ فایل تصویر جدا در PageModel می‌آید.</summary>
public class HeroSlideInput
{
    /// <summary>خالی = اسلاید جدید.</summary>
    public int? Id { get; set; }

    public string? Title { get; set; }
    public string? Subtitle { get; set; }

    /// <summary>مسیر داخلی (با «/») یا نشانی کامل http/https؛ اختیاری.</summary>
    public string? LinkUrl { get; set; }

    /// <summary>رده‌های سنی هدف (چند رده)؛ هیچ‌کدام = برای همه‌ی رده‌ها.</summary>
    public List<int> AgeGroupIds { get; set; } = [];

    public bool IsActive { get; set; } = true;
}
