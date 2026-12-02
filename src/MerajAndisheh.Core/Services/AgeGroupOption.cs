using MerajAndisheh.Core.Domain;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// نمای سبک و فقط‌خواندنی یک رده‌ی سنی فعال (برای دروازه‌ی سن، تم و قواعد محتوا).
/// از دیتابیس خوانده و کوتاه‌مدت نگه داشته می‌شود (IAgeGroupCatalog).
/// </summary>
public sealed record AgeGroupOption(int Id, string Key, string Name, int MinAge, int? MaxAge, string ThemeKey, int SortOrder)
{
    /// <summary>رده‌ی کودک: فیلتر سخت محتوا (بخش ۳.۲).</summary>
    public bool IsChild => string.Equals(Key, AgeGroupKeys.Child, StringComparison.OrdinalIgnoreCase);
}
