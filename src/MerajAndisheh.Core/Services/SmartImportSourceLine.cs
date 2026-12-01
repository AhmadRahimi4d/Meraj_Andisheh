namespace MerajAndisheh.Core.Services;

/// <summary>یک منبعِ خوانده‌شده از بخش [منابع] (نشانی فقط اگر معتبر بوده).</summary>
public sealed record SmartImportSourceLine(string Title, string? Url, string? Note);
