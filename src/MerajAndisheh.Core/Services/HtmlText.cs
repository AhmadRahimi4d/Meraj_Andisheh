using System.Net;
using System.Text.RegularExpressions;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// متنِ ساده‌ی یک HTML (برای ساخت SearchText از متن مقاله). فقط برای تبدیل HTML «پاک‌سازی‌شده» به متن است
/// و جای پاک‌سازی امنیتی را نمی‌گیرد.
/// </summary>
public static partial class HtmlText
{
    [GeneratedRegex("<(script|style)\\b[^>]*>.*?</\\1\\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex ScriptOrStyle();

    [GeneratedRegex("<[^>]*>", RegexOptions.CultureInvariant)]
    private static partial Regex AnyTag();

    /// <summary>برچسب‌ها را برمی‌دارد (به‌جای هر برچسب یک فاصله) و نویسه‌های HTML را (&amp;amp; و ...) به متن برمی‌گرداند.</summary>
    public static string ToPlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return string.Empty;

        var withoutScripts = ScriptOrStyle().Replace(html, " ");
        var withoutTags = AnyTag().Replace(withoutScripts, " ");
        return WebUtility.HtmlDecode(withoutTags);
    }
}
