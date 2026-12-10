using System.Globalization;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// قواعد خالص صفحه‌ی اصلی (مرحله‌ی ۱۸): سقف‌ها، پنجره‌ی «برترین‌های هفته»، تعداد مورد در هر قفسه،
/// نمایش اسلاید بر اساس رده‌ی سنی و اعتبار لینک اسلاید.
/// </summary>
public static class HomeRules
{
    public const int SlideTitleMaxLength = 200;
    public const int SlideSubtitleMaxLength = 300;
    public const int LinkMaxLength = 500;
    public const int ShelfTitleMaxLength = 150;

    /// <summary>پنجره‌ی «برترین‌های هفته» (بخش ۳.۱۱): ۷ روز اخیر.</summary>
    public const int TrendingDays = 7;

    public const int DefaultItemsPerShelf = 12;
    public const int MinItemsPerShelf = 1;
    public const int MaxItemsPerShelf = 24;

    /// <summary>بازدیدهای قدیمی‌تر از این لحظه در «برترین‌های هفته» نمی‌شمارند. مثال: امروز ۱۰ ام ← از ۳ ام به بعد.</summary>
    public static DateTime TrendingSince(DateTime utcNow) => utcNow.AddDays(-TrendingDays);

    /// <summary>تعداد مورد هر قفسه از تنظیم Home.ItemsPerShelf؛ مقدار خالی یا نامعتبر ← ۱۲؛ همیشه بین ۱ تا ۲۴.</summary>
    public static int ItemsPerShelf(string? settingValue)
    {
        var normalized = DigitNormalizer.ToLatin(settingValue ?? string.Empty).Trim();
        if (!int.TryParse(normalized, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
            return DefaultItemsPerShelf;

        return Math.Clamp(value, MinItemsPerShelf, MaxItemsPerShelf);
    }

    /// <summary>
    /// اسلاید بدون رده‌ی سنی برای همه است؛ اسلاید دارای یک یا چند رده فقط برای همان رده‌ها دیده می‌شود.
    /// مثال: اسلاید «کودک و نوجوان» برای جوان نمایش داده نمی‌شود.
    /// </summary>
    public static bool IsSlideVisible(IReadOnlyCollection<int> slideAgeGroupIds, int viewerAgeGroupId)
        => slideAgeGroupIds.Count == 0 || slideAgeGroupIds.Contains(viewerAgeGroupId);

    /// <summary>
    /// لینک اسلاید (اختیاری): خالی مجاز است (null)؛ مسیر داخلی باید با «/» شروع شود (نه «//» و نه «\»)
    /// و فاصله یا نویسه‌ی کنترلی نداشته باشد؛ در غیر این صورت باید نشانی مطلق http یا https باشد.
    /// </summary>
    public static string? NormalizeLink(string? link, out bool valid)
    {
        var text = link?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            valid = true;
            return null;
        }

        if (text.StartsWith('/'))
        {
            valid = !text.StartsWith("//", StringComparison.Ordinal)
                    && !text.Contains('\\')
                    && !text.Any(c => char.IsWhiteSpace(c) || char.IsControl(c));
            return valid ? text : null;
        }

        valid = ExternalLinkRules.TryNormalize(text, out var normalized);
        return valid ? normalized : null;
    }
}
