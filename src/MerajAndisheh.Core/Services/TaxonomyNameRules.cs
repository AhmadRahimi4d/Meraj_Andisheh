using System.Globalization;
using System.Text;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// قواعد نام و مقادیر ساده‌ی طبقه‌بندی‌ها (مرحله‌ی ۸): پاک‌سازی ورودی، سقف طول‌ها (هم‌اندازه‌ی ستون‌های دیتابیس)
/// و «شکل استاندارد» نام برای تشخیص تکراری. منطق خالص.
/// </summary>
public static class TaxonomyNameRules
{
    public const int TopicNameMaxLength = 100;
    public const int TagNameMaxLength = 60;
    public const int PersonNameMaxLength = 100;
    public const int PersonBioMaxLength = 1000;
    public const int ImpactLevelNameMaxLength = 40;
    public const int AgeGroupNameMaxLength = 60;
    public const int IconMaxLength = 50;

    public const int SortOrderMin = 0;
    public const int SortOrderMax = 9999;

    /// <summary>
    /// فاصله‌های دور و نویسه‌های کنترلی را برمی‌دارد و فاصله‌های پشت‌سرهم را یکی می‌کند.
    /// نیم‌فاصله (ZWNJ) حفظ می‌شود چون در فارسی معنا دارد.
    /// </summary>
    public static string Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var sb = new StringBuilder(text.Length);
        var pendingSpace = false;

        foreach (var c in text)
        {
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

            sb.Append(c);
        }

        return sb.ToString();
    }

    /// <summary>
    /// شکل استانداردِ نام برای تشخیص تکراری: «ي/ك» عربی ← «ی/ک»، ارقام فارسی و عربی ← لاتین، حذف کشیده و اعراب،
    /// حذف همه‌ی فاصله‌ها و نیم‌فاصله‌ها و حروف کوچک. پس «می‌شود»، «میشود» و «می شود» یکسان‌اند.
    /// </summary>
    public static string Canonical(string? text)
    {
        var sb = new StringBuilder();

        foreach (var original in Clean(text).Normalize(NormalizationForm.FormKC))
        {
            var c = original switch
            {
                '\u064A' or '\u0649' => '\u06CC',
                '\u0643' => '\u06A9',
                _ => original
            };

            if (c is >= '\u0660' and <= '\u0669') c = (char)('0' + (c - '\u0660'));
            else if (c is >= '\u06F0' and <= '\u06F9') c = (char)('0' + (c - '\u06F0'));

            if (c == '\u0640' || c == '\u200C' || char.IsWhiteSpace(c)) continue; // کشیده، نیم‌فاصله، فاصله
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue; // اعراب

            sb.Append(char.ToLowerInvariant(c));
        }

        return sb.ToString();
    }

    /// <summary>خطای نام (خالی یا بلندتر از سقف)، یا null اگر نام (پاک‌شده) درست باشد.</summary>
    public static TaxonomyError? ValidateName(string cleanedName, int maxLength)
    {
        if (cleanedName.Length == 0) return TaxonomyError.NameRequired;
        if (cleanedName.Length > maxLength) return TaxonomyError.NameTooLong;
        return null;
    }

    public static bool IsValidSortOrder(int sortOrder) => sortOrder is >= SortOrderMin and <= SortOrderMax;
}
