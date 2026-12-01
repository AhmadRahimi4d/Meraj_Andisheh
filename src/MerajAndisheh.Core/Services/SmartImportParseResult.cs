namespace MerajAndisheh.Core.Services;

/// <summary>
/// نتیجه‌ی خواندن خروجی هوش مصنوعی. اگر Errors خالی باشد Data پر است و می‌شود پیش‌نمایش را نشان داد؛
/// وگرنه Data خالی است و چیزی نباید ذخیره شود.
/// </summary>
public sealed record SmartImportParseResult(
    SmartImportData? Data,
    IReadOnlyList<SmartImportIssue> Errors,
    IReadOnlyList<SmartImportIssue> Warnings)
{
    public bool Succeeded => Errors.Count == 0 && Data is not null;

    public static SmartImportParseResult Fail(params SmartImportIssue[] errors) => new(null, errors, []);
}
