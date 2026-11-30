namespace MerajAndisheh.Infrastructure.Content;

/// <summary>گزینه‌های انتخابیِ تب‌های «طبقه‌بندی» و «مخاطب» در فرم محتوا.</summary>
public sealed record ContentFormOptions(
    IReadOnlyList<ContentOption> Topics,
    IReadOnlyList<ContentOption> Tags,
    IReadOnlyList<ContentOption> People,
    IReadOnlyList<ContentOption> ImpactLevels,
    IReadOnlyList<ContentOption> AgeGroups);
