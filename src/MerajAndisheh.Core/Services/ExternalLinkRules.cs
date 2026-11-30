namespace MerajAndisheh.Core.Services;

/// <summary>
/// قواعد لینک خارجی (بخش ۳.۴): فقط نشانی مطلق http یا https، بدون نام‌کاربری و رمز در نشانی،
/// حداکثر ۱۰۰۰ نویسه. میزبان‌های مجاز برای نمایش درون‌سایتی (embed) در مرحله‌ی ۱۳ بررسی می‌شود.
/// </summary>
public static class ExternalLinkRules
{
    /// <summary>نشانیِ پاک‌شده (Uri.AbsoluteUri) یا false اگر معتبر نباشد.</summary>
    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = string.Empty;

        var text = input?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > Domain.ContentLimits.UrlMaxLength) return false;

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
        if (!string.IsNullOrEmpty(uri.UserInfo)) return false;
        if (string.IsNullOrEmpty(uri.Host)) return false;

        var absolute = uri.AbsoluteUri;
        if (absolute.Length > Domain.ContentLimits.UrlMaxLength) return false;

        normalized = absolute;
        return true;
    }

    /// <summary>نام میزبان یک نشانی معتبر (برای نمایش)، یا null.</summary>
    public static string? HostOf(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host : null;
}
