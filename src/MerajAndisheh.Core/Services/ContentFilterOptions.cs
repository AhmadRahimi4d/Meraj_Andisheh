namespace MerajAndisheh.Core.Services;

/// <summary>گزینه‌های فیلتر بانک محتوا که از جدول‌ها می‌آیند (موضوع از <see cref="TopicTree"/> و قالب از enum).</summary>
public sealed record ContentFilterOptions(
    IReadOnlyList<FilterOption> Tags,
    IReadOnlyList<FilterOption> People,
    IReadOnlyList<FilterOption> ImpactLevels);
