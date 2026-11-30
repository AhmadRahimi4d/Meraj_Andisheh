namespace MerajAndisheh.Core.Abstractions;

/// <summary>
/// پاک‌سازی HTML متن مقاله و صفحه‌های ثابت (بخش ۹ سند: HtmlSanitizer). فقط برچسب‌های امن نگه داشته می‌شود؛
/// اسکریپت، رویدادهای onclick، iframe و مانند آن همیشه برداشته می‌شود.
/// </summary>
public interface IContentHtmlSanitizer
{
    /// <summary>HTML پاک‌شده؛ برای ورودی خالی رشته‌ی خالی.</summary>
    string Sanitize(string? html);
}
