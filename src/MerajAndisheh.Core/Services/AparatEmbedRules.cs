using System.Text.RegularExpressions;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// تعبیه‌ی ویدیوی آپارات (بخش ۳.۴): فقط میزبان‌های فهرست سفید و فقط شکل‌های شناخته‌شده‌ی نشانی.
/// نشانی صفحه‌ی ویدیو «https://www.aparat.com/v/{شناسه}» به نشانی تعبیه تبدیل می‌شود
/// («https://www.aparat.com/video/video/embed/videohash/{شناسه}/vt/frame»)؛ نشانی تعبیه‌ی آماده هم پذیرفته می‌شود.
/// نشانی تعبیه از روی شناسه‌ی بررسی‌شده ساخته می‌شود، نه از روی متن ورودی؛ پس چیز دیگری به iframe نمی‌رسد.
/// میزبان‌های دیگر تعبیه نمی‌شوند (فقط دکمه‌ی «مشاهده در منبع»).
/// </summary>
public static class AparatEmbedRules
{
    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "aparat.com", "www.aparat.com"
    };

    // [0-9a-zA-Z] عمداً صریح است (بدون ارقام یونیکد دیگر)
    private static readonly Regex PagePath = new(
        "^/v/(?<id>[0-9a-zA-Z]{3,32})/?\\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex EmbedPath = new(
        "^/video/video/embed/videohash/(?<id>[0-9a-zA-Z]{3,32})/vt/frame/?\\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static bool IsAllowedHost(string? host) => host is not null && AllowedHosts.Contains(host);

    public static bool TryBuildEmbedUrl(string? url, out string embedUrl)
    {
        embedUrl = string.Empty;

        if (!ExternalLinkRules.TryNormalize(url, out var normalized)) return false;

        var uri = new Uri(normalized);
        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) return false;
        if (!IsAllowedHost(uri.Host)) return false;

        var path = uri.AbsolutePath;
        var match = PagePath.Match(path);
        if (!match.Success) match = EmbedPath.Match(path);
        if (!match.Success) return false;

        embedUrl = "https://www.aparat.com/video/video/embed/videohash/" + match.Groups["id"].Value + "/vt/frame";
        return true;
    }
}
