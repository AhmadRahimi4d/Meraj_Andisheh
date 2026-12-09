namespace MerajAndisheh.Web.Models.Admin;

/// <summary>فرم صفحه‌ی ثابت (ساخت و ویرایش). متن پیش از ذخیره پاک‌سازی می‌شود.</summary>
public class StaticPageInput
{
    /// <summary>خالی = صفحه‌ی جدید.</summary>
    public int? Id { get; set; }

    public string? Slug { get; set; }
    public string? Title { get; set; }
    public string? Body { get; set; }
    public bool ShowInFooter { get; set; } = true;
}
