namespace MerajAndisheh.Web.Models.Admin;

/// <summary>فرم سطح اثرگذاری (ساخت و ویرایش).</summary>
public class ImpactLevelInput
{
    /// <summary>خالی = سطح جدید.</summary>
    public int? Id { get; set; }

    public string? Name { get; set; }

    /// <summary>خالی یعنی ۰.</summary>
    public int? SortOrder { get; set; }
}
