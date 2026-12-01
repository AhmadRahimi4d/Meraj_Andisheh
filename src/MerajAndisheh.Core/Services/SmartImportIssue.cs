namespace MerajAndisheh.Core.Services;

/// <summary>یک مشکل در خروجی هوش مصنوعی؛ Argument مقدار یا نامِ مربوط برای نمایش در متن فارسی است.</summary>
public sealed record SmartImportIssue(SmartImportIssueCode Code, string? Argument = null);
