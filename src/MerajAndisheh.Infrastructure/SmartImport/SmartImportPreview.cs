using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Infrastructure.SmartImport;

/// <summary>
/// پیش‌نمایش ورود هوشمند: داده‌ی خوانده‌شده و تطبیق آن با سایت. موضوع، برچسب و شخصیت ناموجود «پیشنهاد ساخت» می‌شوند؛
/// رده‌ی سنی و اثرگذاری ناموجود فقط هشدار است (ساخته نمی‌شوند). AgeGroupIds و ImpactLevelId تطبیق‌خورده‌ها هستند.
/// </summary>
public sealed record SmartImportPreview(
    SmartImportData Data,
    IReadOnlyList<SmartImportTopicMatch> Topics,
    IReadOnlyList<SmartImportNameMatch> Tags,
    IReadOnlyList<SmartImportNameMatch> People,
    IReadOnlyList<int> AgeGroupIds,
    int? ImpactLevelId,
    IReadOnlyList<SmartImportIssue> Warnings)
{
    /// <summary>آیا چیزی برای ساختن پیشنهاد شده است؟</summary>
    public bool HasCreateSuggestions
        => Topics.Any(t => !t.Exists) || Tags.Any(t => !t.Exists) || People.Any(p => !p.Exists);
}
