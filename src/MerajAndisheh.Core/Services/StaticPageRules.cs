using System.Text.RegularExpressions;

namespace MerajAndisheh.Core.Services;

/// <summary>قواعد خالص صفحه‌های ثابت (مرحله‌ی ۱۸): سقف‌ها و قالب نشانی (slug).</summary>
public static class StaticPageRules
{
    public const int SlugMaxLength = 80;
    public const int TitleMaxLength = 200;
    public const int BodyMaxLength = 50_000;

    private static readonly Regex SlugPattern = new(
        "^[a-z0-9]+(-[a-z0-9]+)*\\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>نشانی تمیز: دور آن پاک و حروف کوچک می‌شود. مثال: « About-Us » ← «about-us».</summary>
    public static string CleanSlug(string? slug) => (slug ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>فقط حروف کوچک لاتین، رقم و خط تیره‌ی میانی؛ حداکثر ۸۰ نویسه. مثال: «terms-2» معتبر؛ «a b»، «-a»، «a--b» نامعتبر.</summary>
    public static bool IsValidSlug(string? slug)
        => !string.IsNullOrEmpty(slug) && slug.Length <= SlugMaxLength && SlugPattern.IsMatch(slug);
}
