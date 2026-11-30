using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Web.Models.Admin;

/// <summary>
/// فرم محتوا با پنج تب: اطلاعات، فایل‌ها، منابع، طبقه‌بندی، مخاطب. فایل‌های آپلودی (تصویر شاخص و فایل تازه)
/// جدا در PageModel می‌آیند. شناسه‌ی محتوا از مسیر صفحه می‌آید.
/// </summary>
public class ContentInput
{
    // تب اطلاعات
    public string? Title { get; set; }
    public string? Summary { get; set; }
    public ContentFormat? Format { get; set; } = ContentFormat.Article;
    public string? Body { get; set; }
    public int? ImpactLevelId { get; set; }
    public int? ReadWatchMinutes { get; set; }
    public bool IsFeatured { get; set; }

    // تب فایل‌ها
    public List<ContentFileFormInput> Files { get; set; } = [];
    public List<int> RemoveFileIds { get; set; } = [];
    public FileKind NewFileKind { get; set; } = FileKind.Main;
    public string? ExternalUrl { get; set; }
    public FileKind ExternalKind { get; set; } = FileKind.Main;

    // تب منابع
    public List<ContentSourceFormInput> Sources { get; set; } = [];

    // تب طبقه‌بندی
    public List<int> TopicIds { get; set; } = [];
    public List<int> TagIds { get; set; } = [];
    public List<int> PersonIds { get; set; } = [];

    // تب مخاطب
    public List<int> AgeGroupIds { get; set; } = [];
}
