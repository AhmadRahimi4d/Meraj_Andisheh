using MerajAndisheh.Core.Domain;

namespace MerajAndisheh.Core.Services;

/// <summary>قواعد خالص پروفایل (مرحله‌ی ۱۵): نام نمایشی و تأیید حذف حساب.</summary>
public static class ProfileRules
{
    /// <summary>
    /// نام نمایشی تمیزشده، یا null اگر نامعتبر است: فاصله‌های کناره‌ها حذف، فاصله‌های پشت‌سرهم یکی،
    /// الزامی، حداکثر ۶۰ نویسه (AccountRules)، بدون نویسه‌ی کنترلی. همان قاعده‌ی ثبت‌نام (طول)، سخت‌گیرانه‌تر برای کنترلی‌ها.
    /// </summary>
    public static string? NormalizeDisplayName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var parts = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var name = string.Join(' ', parts);

        if (name.Length == 0 || name.Length > AccountRules.DisplayNameMaxLength) return null;
        if (name.Any(char.IsControl)) return null;

        return name;
    }

    /// <summary>
    /// تأیید حذف حساب برای حساب بدون رمز (ثبت‌نام‌شده با موبایل): کاربر نام نمایشی خودش را دقیقاً بنویسد.
    /// (حساب دارای رمز با خود رمز تأیید می‌شود؛ آن در صفحه با Identity بررسی می‌شود.)
    /// </summary>
    public static bool DeletionConfirmationMatches(string? typed, string? displayName)
    {
        if (string.IsNullOrWhiteSpace(typed) || string.IsNullOrWhiteSpace(displayName)) return false;

        return string.Equals(NormalizeDisplayName(typed), NormalizeDisplayName(displayName), StringComparison.Ordinal);
    }
}
