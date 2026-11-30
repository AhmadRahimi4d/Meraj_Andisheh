using System.Globalization;
using System.Text;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// نرمال‌سازی متن فارسی برای جستجو (بخش ۳.۷ سند). ستون ContentItem.SearchText و متن جستجوی کاربر (مرحله‌ی ۱۲)
/// هر دو با همین قاعده نرمال می‌شوند:
/// «ي» و «ك» عربی ← «ی» و «ک»؛ ارقام فارسی و عربی ← لاتین؛ حذف کشیده و اعراب؛
/// نیم‌فاصله حذف می‌شود («می‌شود» ← «میشود»)؛ فاصله‌های پشت‌سرهم یکی می‌شود؛ حروف لاتین کوچک.
/// «می شود» (با فاصله‌ی واقعی) با «میشود» یکی نمی‌شود؛ جستجوی چندکلمه‌ای در مرحله‌ی ۱۲ هر کلمه را جدا می‌جوید.
/// </summary>
public static class SearchTextNormalizer
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var sb = new StringBuilder(text.Length);
        var pendingSpace = false;

        foreach (var original in text.Normalize(NormalizationForm.FormKC))
        {
            var c = original switch
            {
                '\u064A' or '\u0649' => '\u06CC', // ي و ى
                '\u0643' => '\u06A9',             // ك
                _ => original
            };

            if (c is >= '\u0660' and <= '\u0669') c = (char)('0' + (c - '\u0660'));
            else if (c is >= '\u06F0' and <= '\u06F9') c = (char)('0' + (c - '\u06F0'));

            if (c == '\u0640' || c == '\u200C') continue; // کشیده و نیم‌فاصله
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue; // اعراب

            if (char.IsWhiteSpace(c))
            {
                pendingSpace = sb.Length > 0;
                continue;
            }

            if (char.IsControl(c)) continue;

            if (pendingSpace)
            {
                sb.Append(' ');
                pendingSpace = false;
            }

            sb.Append(char.ToLowerInvariant(c));
        }

        return sb.ToString();
    }

    /// <summary>چند بخش متن (عنوان، خلاصه، نام موضوع‌ها و ...) را به یک متن جستجوی نرمال تبدیل می‌کند.</summary>
    public static string Build(IEnumerable<string?> parts)
        => Normalize(string.Join(' ', parts.Where(p => !string.IsNullOrWhiteSpace(p))));
}
