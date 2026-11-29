namespace MerajAndisheh.Web.Models.Admin;

/// <summary>فرم موضوع (ساخت و ویرایش).</summary>
public class TopicInput
{
    /// <summary>خالی = موضوع جدید.</summary>
    public int? Id { get; set; }

    /// <summary>خالی = موضوع ریشه.</summary>
    public int? ParentId { get; set; }

    public string? Name { get; set; }
    public string? Icon { get; set; }

    /// <summary>خالی یعنی ۰.</summary>
    public int? SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
