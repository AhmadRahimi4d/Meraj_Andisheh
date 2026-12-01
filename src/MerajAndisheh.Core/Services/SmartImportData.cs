using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// داده‌ی خوانده‌شده از خروجی هوش مصنوعی. هنوز با سایت تطبیق داده نشده است: موضوع‌ها مسیر نام‌اند (مثلاً
/// «تاریخ > ایران معاصر»)، و برچسب، شخصیت، رده‌ی سنی و اثرگذاری فقط نام‌اند. BodyHtml متن مقاله به HTML ساده
/// (هنوز پاک‌سازی امنیتی نشده؛ سرویس ذخیره‌ی محتوا آن را پاک می‌کند).
/// </summary>
public sealed record SmartImportData(
    string Title,
    string? Summary,
    ContentFormat Format,
    IReadOnlyList<IReadOnlyList<string>> TopicPaths,
    IReadOnlyList<string> Tags,
    IReadOnlyList<string> People,
    IReadOnlyList<string> AgeGroups,
    string? Impact,
    int? Minutes,
    IReadOnlyList<SmartImportSourceLine> Sources,
    string? BodyHtml);
