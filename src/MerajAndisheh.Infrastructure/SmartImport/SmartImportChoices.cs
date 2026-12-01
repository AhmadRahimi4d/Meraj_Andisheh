namespace MerajAndisheh.Infrastructure.SmartImport;

/// <summary>
/// انتخاب‌های مدیر در پیش‌نمایش: کدام «پیشنهاد ساخت»ها ساخته و وصل شوند (بر اساس Index هر مورد در پیش‌نمایش).
/// پیش‌فرض: هیچ‌کدام.
/// </summary>
public sealed record SmartImportChoices(
    IReadOnlyCollection<int> CreateTopicIndexes,
    IReadOnlyCollection<int> CreateTagIndexes,
    IReadOnlyCollection<int> CreatePersonIndexes)
{
    public static SmartImportChoices None { get; } = new([], [], []);

    public bool Any => CreateTopicIndexes.Count + CreateTagIndexes.Count + CreatePersonIndexes.Count > 0;
}
