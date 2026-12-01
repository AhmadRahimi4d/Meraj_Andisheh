using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// تبدیل متن ساده‌ی خروجی هوش مصنوعی به HTMLِ ساده‌ی مقاله (مرحله‌ی ۱۰). پشتیبانی: پاراگراف (جداشده با خط خالی)،
/// سرتیتر (#)، فهرست نقطه‌ای و شماره‌دار، نقل‌قول (>)، **پررنگ**، *کج* و لینک [متن](نشانی).
/// متن همیشه HTML-Encode می‌شود. اگر متن خودش HTML باشد دست‌نخورده برمی‌گردد (پاک‌سازی امنیتی با سرویس ذخیره‌ی محتواست).
/// </summary>
public static partial class PlainTextHtml
{
    [GeneratedRegex("</?(p|div|br|h[1-6]|ul|ol|li|strong|b|em|i|u|a|blockquote|span)\\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HtmlTag();

    [GeneratedRegex("^(#{1,4})\\s+(.+)$", RegexOptions.CultureInvariant)]
    private static partial Regex Heading();

    [GeneratedRegex("^\\s*(?:[-*•·])\\s+(.+)$", RegexOptions.CultureInvariant)]
    private static partial Regex Bullet();

    [GeneratedRegex("^\\s*\\d{1,3}[.)]\\s+(.+)$", RegexOptions.CultureInvariant)]
    private static partial Regex Numbered();

    [GeneratedRegex("^>\\s?(.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex Quote();

    [GeneratedRegex("\\*\\*(.+?)\\*\\*", RegexOptions.CultureInvariant)]
    private static partial Regex Bold();

    [GeneratedRegex("(?<![\\*\\w])\\*(?!\\s)(.+?)(?<!\\s)\\*(?![\\*\\w])", RegexOptions.CultureInvariant)]
    private static partial Regex Italic();

    [GeneratedRegex("\\[([^\\]]+)\\]\\((https?://[^)\\s]+|mailto:[^)\\s]+)\\)", RegexOptions.CultureInvariant)]
    private static partial Regex Link();

    /// <summary>آیا متن از قبل HTML است (برچسب‌های ساده‌ی مقاله دارد)؟</summary>
    public static bool LooksLikeHtml(string text) => HtmlTag().IsMatch(text);

    public static string ToHtml(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var trimmed = text.Trim();
        if (LooksLikeHtml(trimmed)) return trimmed;

        var html = new StringBuilder();
        var paragraph = new List<string>();
        var listItems = new List<string>();
        string? listTag = null;

        void FlushParagraph()
        {
            if (paragraph.Count == 0) return;
            html.Append("<p>").Append(Inline(string.Join(" ", paragraph))).Append("</p>");
            paragraph.Clear();
        }

        void FlushList()
        {
            if (listTag is null) return;
            html.Append('<').Append(listTag).Append('>');
            foreach (var item in listItems) html.Append("<li>").Append(Inline(item)).Append("</li>");
            html.Append("</").Append(listTag).Append('>');
            listItems.Clear();
            listTag = null;
        }

        foreach (var rawLine in trimmed.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var line = rawLine.TrimEnd();

            if (line.Trim().Length == 0)
            {
                FlushParagraph();
                FlushList();
                continue;
            }

            var heading = Heading().Match(line.Trim());
            if (heading.Success)
            {
                FlushParagraph();
                FlushList();
                // «#» (تیتر اصلی) در صفحه‌ی محتوا جداگانه می‌آید؛ پس از h2 شروع می‌کنیم
                var level = Math.Clamp(heading.Groups[1].Length, 2, 4);
                html.Append($"<h{level}>").Append(Inline(heading.Groups[2].Value.Trim())).Append($"</h{level}>");
                continue;
            }

            var bullet = Bullet().Match(line);
            if (bullet.Success)
            {
                FlushParagraph();
                if (listTag != "ul") { FlushList(); listTag = "ul"; }
                listItems.Add(bullet.Groups[1].Value.Trim());
                continue;
            }

            var numbered = Numbered().Match(line);
            if (numbered.Success)
            {
                FlushParagraph();
                if (listTag != "ol") { FlushList(); listTag = "ol"; }
                listItems.Add(numbered.Groups[1].Value.Trim());
                continue;
            }

            var quote = Quote().Match(line.Trim());
            if (quote.Success)
            {
                FlushParagraph();
                FlushList();
                html.Append("<blockquote>").Append(Inline(quote.Groups[1].Value.Trim())).Append("</blockquote>");
                continue;
            }

            FlushList();
            paragraph.Add(line.Trim());
        }

        FlushParagraph();
        FlushList();
        return html.ToString();
    }

    private static string Inline(string text)
    {
        var encoded = WebUtility.HtmlEncode(text);
        encoded = Link().Replace(encoded, "<a href=\"$2\">$1</a>");
        encoded = Bold().Replace(encoded, "<strong>$1</strong>");
        encoded = Italic().Replace(encoded, "<em>$1</em>");
        return encoded;
    }
}
