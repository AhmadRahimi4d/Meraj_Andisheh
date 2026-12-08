using System.Text.RegularExpressions;
using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

public enum ContentRequestValidation
{
    Ok = 0,
    TitleEmpty = 1,
    TitleTooLong = 2,
    DescriptionEmpty = 3,
    DescriptionTooLong = 4,
    LinkInvalid = 5
}

/// <summary>
/// قواعد خالص درخواست محتوا (بخش ۳.۱۳): اعتبارسنجی فیلدها، تعریف «درخواست باز» و سقف ۳ درخواست باز.
/// مثال: کاربر با ۳ درخواست «ثبت‌شده/در حال انجام» نمی‌تواند چهارمی ثبت کند؛ بعد از «انجام‌شده» یا «ردشده» شدن یکی می‌تواند.
/// </summary>
public static class ContentRequestRules
{
    public const int TitleMaxLength = 150;
    public const int DescriptionMaxLength = 2000;
    public const int AdminNoteMaxLength = 1000;
    public const int MaxOpenPerUser = 3;

    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>باز = ثبت‌شده یا در حال انجام. انجام‌شده و ردشده در سقف ۳ نمی‌شمارند.</summary>
    public static bool IsOpen(ContentRequestStatus status)
        => status is ContentRequestStatus.Submitted or ContentRequestStatus.InProgress;

    /// <summary>عنوان تمیز: فاصله‌ها و خط‌های جدید پشت‌سرهم یک فاصله می‌شوند. null اگر چیزی نمانده باشد.</summary>
    public static string? CleanTitle(string? title)
    {
        var text = title is null ? null : Whitespace.Replace(title, " ").Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>توضیح تمیز: فقط فاصله‌های کناره‌ها حذف می‌شود (خط‌های جدید داخل متن می‌ماند). null اگر خالی باشد.</summary>
    public static string? CleanDescription(string? description)
    {
        var text = description?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>یادداشت مدیر تمیز؛ خالی یعنی بدون یادداشت (null).</summary>
    public static string? CleanNote(string? note)
    {
        var text = note?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    public static bool IsNoteTooLong(string? note)
        => (CleanNote(note)?.Length ?? 0) > AdminNoteMaxLength;

    /// <summary>
    /// لینک اختیاری: خالی مجاز است (null). در غیر این صورت باید نشانی مطلق http یا https باشد (ExternalLinkRules).
    /// valid=false یعنی لینک نامعتبر است.
    /// </summary>
    public static string? NormalizeLink(string? link, out bool valid)
    {
        var text = link?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            valid = true;
            return null;
        }

        valid = ExternalLinkRules.TryNormalize(text, out var normalized);
        return valid ? normalized : null;
    }

    public static ContentRequestValidation Validate(string? title, string? description, string? link)
    {
        var cleanTitle = CleanTitle(title);
        if (cleanTitle is null) return ContentRequestValidation.TitleEmpty;
        if (cleanTitle.Length > TitleMaxLength) return ContentRequestValidation.TitleTooLong;

        var cleanDescription = CleanDescription(description);
        if (cleanDescription is null) return ContentRequestValidation.DescriptionEmpty;
        if (cleanDescription.Length > DescriptionMaxLength) return ContentRequestValidation.DescriptionTooLong;

        NormalizeLink(link, out var linkValid);
        return linkValid ? ContentRequestValidation.Ok : ContentRequestValidation.LinkInvalid;
    }

    /// <summary>لینک‌کردن به محتوای منتشرشده فقط برای درخواست «انجام‌شده» مجاز است.</summary>
    public static bool CanLinkContent(ContentRequestStatus status) => status == ContentRequestStatus.Done;

    /// <summary>کلید متنیِ وضعیت برای نشانی و فرم‌ها (submitted، inprogress، done، rejected).</summary>
    public static string StatusKey(ContentRequestStatus status) => status.ToString().ToLowerInvariant();

    public static bool TryParseStatus(string? key, out ContentRequestStatus status)
    {
        foreach (var candidate in Enum.GetValues<ContentRequestStatus>())
        {
            if (string.Equals(StatusKey(candidate), key?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                status = candidate;
                return true;
            }
        }

        status = default;
        return false;
    }
}
