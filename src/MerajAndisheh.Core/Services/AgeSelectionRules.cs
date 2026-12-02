using MerajAndisheh.Core.Domain;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// قواعد تعیین رده‌ی سنی (بخش‌های ۳.۱ و ۱۳ سند). منطق خالص و بدون وابستگی به دیتابیس یا HTTP.
/// ۱) رده‌ی پروفایل (اگر فعال باشد) غالب است. ۲) وگرنه رده‌ی کوکی ma_age (اگر معتبر و فعال باشد).
/// ۳) وگرنه هنوز انتخاب نشده و پیش‌فرض «بزرگسال» است.
/// </summary>
public static class AgeSelectionRules
{
    public static AgeSelection Resolve(int? profileAgeGroupId, string? cookieKey, IReadOnlyList<AgeGroupOption> activeGroups)
    {
        if (profileAgeGroupId is int profileId)
        {
            var fromProfile = activeGroups.FirstOrDefault(g => g.Id == profileId);
            if (fromProfile is not null) return new AgeSelection(fromProfile, true);
        }

        var fromCookie = FindByKey(cookieKey, activeGroups);
        if (fromCookie is not null) return new AgeSelection(fromCookie, true);

        return new AgeSelection(DefaultGroup(activeGroups), false);
    }

    /// <summary>رده‌ی فعال با این کلید (بدون حساسیت به حروف و فاصله)، یا null.</summary>
    public static AgeGroupOption? FindByKey(string? key, IReadOnlyList<AgeGroupOption> activeGroups)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        var clean = key.Trim();
        return activeGroups.FirstOrDefault(g => string.Equals(g.Key, clean, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>رده‌ی پیش‌فرض: «بزرگسال»؛ اگر غیرفعال بود آخرین رده‌ی فعال؛ اگر هیچ رده‌ای نبود null.</summary>
    public static AgeGroupOption? DefaultGroup(IReadOnlyList<AgeGroupOption> activeGroups)
    {
        return activeGroups.FirstOrDefault(g => string.Equals(g.Key, AgeGroupKeys.Adult, StringComparison.OrdinalIgnoreCase))
               ?? activeGroups.OrderBy(g => g.SortOrder).ThenBy(g => g.Id).LastOrDefault();
    }
}
