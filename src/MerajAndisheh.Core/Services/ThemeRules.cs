namespace MerajAndisheh.Core.Services;

/// <summary>
/// انتخاب تم صفحه (بخش ۷.۱). اولویت: ۱) تم رده‌ی سنیِ انتخاب‌شده، ۲) فقط در توسعه ?theme= (وقتی رده‌ای انتخاب نشده)،
/// ۳) تم پیش‌فرض. منطق خالص.
/// </summary>
public static class ThemeRules
{
    /// <param name="chosenAgeThemeKey">تم رده‌ی انتخاب‌شده؛ null اگر کاربر هنوز رده‌ای انتخاب نکرده.</param>
    /// <param name="developmentOverride">مقدار ?theme= (فقط در حالت توسعه؛ در تولید همیشه null).</param>
    public static string Resolve(string? chosenAgeThemeKey, string? developmentOverride)
    {
        if (!string.IsNullOrWhiteSpace(chosenAgeThemeKey)) return ThemeCatalog.Normalize(chosenAgeThemeKey);
        if (ThemeCatalog.IsValid(developmentOverride)) return ThemeCatalog.Normalize(developmentOverride);
        return ThemeCatalog.Default;
    }
}
