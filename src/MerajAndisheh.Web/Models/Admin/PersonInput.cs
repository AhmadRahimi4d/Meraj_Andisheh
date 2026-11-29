namespace MerajAndisheh.Web.Models.Admin;

/// <summary>فرم شخصیت (ساخت و ویرایش)؛ فایل عکس جدا در PageModel می‌آید.</summary>
public class PersonInput
{
    /// <summary>خالی = شخصیت جدید.</summary>
    public int? Id { get; set; }

    public string? Name { get; set; }
    public string? Bio { get; set; }

    /// <summary>برداشتن عکس فعلی (وقتی عکس تازه‌ای انتخاب نشده باشد).</summary>
    public bool RemovePhoto { get; set; }
}
