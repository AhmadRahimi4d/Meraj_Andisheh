using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Web.Models.Admin;

/// <summary>فرم قفسه‌ی صفحه‌ی اصلی (ساخت و ویرایش).</summary>
public class HomeShelfInput
{
    /// <summary>خالی = قفسه‌ی جدید.</summary>
    public int? Id { get; set; }

    public string? Title { get; set; }

    public HomeShelfType Type { get; set; } = HomeShelfType.Latest;

    /// <summary>فقط برای نوع ByTopic.</summary>
    public int? TopicId { get; set; }

    public bool IsVisible { get; set; } = true;
}
