namespace MerajAndisheh.Infrastructure.SmartImport;

/// <summary>
/// نام‌های فعلی سایت که داخل متن آماده (Prompt) می‌آید تا هوش مصنوعی از همان‌ها انتخاب کند.
/// TopicPaths مسیر کامل هر موضوع فعال است («تاریخ > ایران معاصر»).
/// </summary>
public sealed record SmartImportPromptData(
    IReadOnlyList<string> TopicPaths,
    IReadOnlyList<string> Tags,
    IReadOnlyList<string> People,
    IReadOnlyList<string> AgeGroups,
    IReadOnlyList<string> ImpactLevels);
