using Ganss.Xss;
using MerajAndisheh.Core.Abstractions;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>
/// پاک‌سازی HTML با کتابخانه‌ی HtmlSanitizer (Ganss.Xss). فقط برچسب‌های ساده‌ی متن مجاز است
/// (پاراگراف، سرتیتر، پررنگ و کج، فهرست، نقل‌قول و لینک)؛ اسکریپت، style، iframe، تصویر، فرم و رویدادهای
/// onclick همگی برداشته می‌شود. لینک فقط با http، https و mailto.
/// </summary>
public sealed class GanssContentHtmlSanitizer : IContentHtmlSanitizer
{
    private static readonly string[] Tags =
    [
        "p", "div", "br", "hr", "h2", "h3", "h4", "strong", "b", "em", "i", "u", "s",
        "ul", "ol", "li", "blockquote", "a", "span", "sub", "sup"
    ];

    private static readonly string[] Attributes = ["href", "title"];

    private static readonly string[] Schemes = ["http", "https", "mailto"];

    public string Sanitize(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return string.Empty;

        // برای هر بار یک نمونه‌ی تازه: تنظیمات نمونه بین درخواست‌ها مشترک نمی‌شود
        var sanitizer = new HtmlSanitizer();

        sanitizer.AllowedTags.Clear();
        foreach (var tag in Tags) sanitizer.AllowedTags.Add(tag);

        sanitizer.AllowedAttributes.Clear();
        foreach (var attribute in Attributes) sanitizer.AllowedAttributes.Add(attribute);

        sanitizer.AllowedSchemes.Clear();
        foreach (var scheme in Schemes) sanitizer.AllowedSchemes.Add(scheme);

        sanitizer.AllowedCssProperties.Clear();

        return sanitizer.Sanitize(html).Trim();
    }
}
