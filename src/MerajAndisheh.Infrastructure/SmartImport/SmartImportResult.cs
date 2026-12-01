using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;

namespace MerajAndisheh.Infrastructure.SmartImport;

/// <summary>
/// نتیجه‌ی ساخت پیش‌نویس از ورود هوشمند. Save موفق یعنی پیش‌نویس ساخته شد (Save.Id)؛ Created* تعداد موضوع، برچسب و شخصیتِ
/// تازه‌ساخته‌شده و Warnings مواردی که ساخته نشد.
/// </summary>
public sealed record SmartImportResult(
    ContentSaveResult Save,
    int CreatedTopics,
    int CreatedTags,
    int CreatedPeople,
    IReadOnlyList<SmartImportIssue> Warnings)
{
    public bool Succeeded => Save.Succeeded;
}
