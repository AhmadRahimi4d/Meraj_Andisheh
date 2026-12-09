using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Domain.Entities;

/// <summary>یک قفسه‌ی صفحه‌ی اصلی (بخش ۶.۶): ترتیب و نمایان/پنهان بودن از پنل (layout.manage).</summary>
public class HomeShelf
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public HomeShelfType Type { get; set; }

    /// <summary>فقط برای نوع ByTopic.</summary>
    public int? TopicId { get; set; }

    public int SortOrder { get; set; }

    public bool IsVisible { get; set; }
}
