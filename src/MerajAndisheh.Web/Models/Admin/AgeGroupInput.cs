namespace MerajAndisheh.Web.Models.Admin;

/// <summary>فرم ویرایش رده‌ی سنی (رده‌ی جدید ساخته نمی‌شود).</summary>
public class AgeGroupInput
{
    public int Id { get; set; }

    public string? Name { get; set; }
    public int? MinAge { get; set; }

    /// <summary>خالی = بدون سقف.</summary>
    public int? MaxAge { get; set; }

    public string? ThemeKey { get; set; }

    /// <summary>خالی یعنی ۰.</summary>
    public int? SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
