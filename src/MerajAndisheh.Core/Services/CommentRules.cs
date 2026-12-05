using System.Text.RegularExpressions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

public enum CommentValidation
{
    Ok = 0,
    Empty = 1,
    TooLong = 2,
    HasLink = 3
}

/// <summary>
/// قواعد خالص نظرات (بخش ۳.۱۲): اعتبارسنجی متن، تعیین وضعیت اولیه و تطبیق کلمه‌ی ممنوع.
/// مثال سند: کاربر ۹ ساله ← «در انتظار تأیید»؛ کاربر ۳۰ ساله همان نظر ← فوری منتشر؛ نظر با کلمه‌ی ممنوع ← صف تأیید.
/// </summary>
public static class CommentRules
{
    public const int DefaultMaxLength = 1000;
    public const int MaxPerHour = 5;
    public const int ReportReasonMaxLength = 300;
    public const int BlockedWordMaxLength = 100;

    private static readonly Regex Link = new(
        @"(https?\s*:\s*/\s*/|ftp\s*:\s*/\s*/|www\s*\.|\b[a-z0-9][a-z0-9-]*\.(?:com|net|org|ir|info|biz|io|me|co|xyz|app|link|ly|tv|ws|cc|ru|top|site|online|shop|club)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>متن تمیز: فاصله‌های کناره‌ها حذف. null یعنی چیزی برای نمایش نمانده.</summary>
    public static string? Clean(string? body)
    {
        var text = body?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    public static CommentValidation Validate(string? body, int maxLength)
    {
        var text = Clean(body);
        if (text is null) return CommentValidation.Empty;
        if (text.Length > maxLength) return CommentValidation.TooLong;
        if (ContainsLink(text)) return CommentValidation.HasLink;

        return CommentValidation.Ok;
    }

    /// <summary>
    /// آیا متن لینک دارد؟ نشانی کامل (http، https، ftp)، «www.»، و دامنه‌ی بدون پیشوند با پسوندهای رایج.
    /// ارقام فارسی و عربی و نیم‌فاصله‌ی دور نقطه هم نرمال می‌شود تا با نوشتار غیرمعمول دور زده نشود.
    /// </summary>
    public static bool ContainsLink(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;

        var normalized = text.Replace('\u200C', ' ').Replace('\u3002', '.').Replace('\uFF0E', '.');
        return Link.IsMatch(normalized);
    }

    /// <summary>وضعیت اولیه‌ی نظر: کودک یا کلمه‌ی ممنوع ← در انتظار؛ وگرنه منتشرشده.</summary>
    public static CommentStatus InitialStatus(bool isChildAuthor, bool containsBlockedWord)
        => isChildAuthor || containsBlockedWord ? CommentStatus.Pending : CommentStatus.Published;

    public static bool IsChild(string? ageGroupKey)
        => string.Equals(ageGroupKey, AgeGroupKeys.Child, StringComparison.Ordinal);

    /// <summary>کلمه‌ی ممنوعِ آماده برای ذخیره (نرمال‌شده، فاصله‌ها یکی)؛ null اگر خالی یا بلندتر از حد باشد.</summary>
    public static string? NormalizeBlockedWord(string? word)
    {
        var normalized = SearchTextNormalizer.Normalize(word);
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > BlockedWordMaxLength) return null;

        return normalized;
    }

    /// <summary>
    /// آیا متن، پس از نرمال‌سازی، یکی از کلمه‌های ممنوع (نرمال‌شده) را دارد؟ تطبیق زیررشته است و فاصله‌ها نادیده گرفته می‌شود
    /// تا «کلمه‌ی بد»، «کلمه ی بد» و «کلمهی بد» یکسان باشند (نیم‌فاصله در نرمال‌سازی حذف می‌شود، فاصله نه).
    /// تطبیق گسترده عمداً است: بدترین حالت یک نظر اضافه در صف تأیید است.
    /// </summary>
    public static bool ContainsBlockedWord(string? body, IEnumerable<string> normalizedWords)
    {
        var text = SearchTextNormalizer.Normalize(body).Replace(" ", string.Empty);
        if (text.Length == 0) return false;

        foreach (var word in normalizedWords)
        {
            var compact = word.Replace(" ", string.Empty);
            if (compact.Length > 0 && text.Contains(compact, StringComparison.Ordinal)) return true;
        }

        return false;
    }

    /// <summary>دلیل گزارش: تمیز و حداکثر ۳۰۰ نویسه (اختیاری؛ خالی مجاز است). null اگر بلندتر از حد باشد.</summary>
    public static string? CleanReportReason(string? reason)
    {
        var text = reason?.Trim() ?? string.Empty;
        return text.Length > ReportReasonMaxLength ? null : text;
    }
}
