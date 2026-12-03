namespace MerajAndisheh.Core.Services;

/// <summary>
/// تشخیص ربات‌های شناخته‌شده از روی User-Agent (بخش ۳.۹: درخواست ربات‌ها شمرده نمی‌شود).
/// User-Agent خالی هم ربات حساب می‌شود (مرورگر واقعی همیشه آن را می‌فرستد).
/// این فهرست کامل نیست و عمداً ساده است؛ ربات‌های ناشناخته با فهرست قابل‌گسترش‌اند.
/// </summary>
public static class BotUserAgentRules
{
    private static readonly string[] Tokens =
    [
        "bot", "crawl", "spider", "slurp", "mediapartners", "facebookexternalhit", "preview",
        "headlesschrome", "lighthouse", "pingdom", "uptime", "monitor", "whatsapp",
        "curl/", "wget/", "python-requests", "python-urllib", "aiohttp", "httpclient", "go-http-client",
        "java/", "libwww", "scrapy", "postmanruntime", "axios/", "node-fetch"
    ];

    public static bool IsBot(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent)) return true;

        foreach (var token in Tokens)
        {
            if (userAgent.Contains(token, StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }
}
