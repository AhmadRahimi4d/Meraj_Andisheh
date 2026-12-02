namespace MerajAndisheh.Core.Services;

/// <summary>
/// تبدیل عبارت جستجوی کاربر به کلمه‌های نرمال (بخش ۳.۷). با همان <see cref="SearchTextNormalizer"/> ستون SearchText نرمال می‌شود؛
/// هر کلمه جدا جستجو می‌شود و همه‌ی کلمه‌ها باید در متن باشند («و»). پس «می شود»، «میشود» و «می‌شود» هر سه همان محتوا را پیدا می‌کنند.
/// </summary>
public static class SearchQueryParser
{
    public static IReadOnlyList<string> Words(string? query)
    {
        var normalized = SearchTextNormalizer.Normalize(query);
        if (normalized.Length == 0) return [];

        return normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Length > ContentSearchLimits.MaxWordLength ? w[..ContentSearchLimits.MaxWordLength] : w)
            .Distinct()
            .Take(ContentSearchLimits.MaxWords)
            .ToList();
    }

    /// <summary>آیا متنِ نرمال‌شده همه‌ی کلمه‌ها را دارد؟ (همتای حافظه‌ای کوئری دیتابیس؛ برای موضوع و شخصیت در پیشنهاد زنده.)</summary>
    public static bool MatchesAll(string normalizedText, IReadOnlyList<string> words)
        => words.Count > 0 && words.All(w => normalizedText.Contains(w, StringComparison.Ordinal));
}
