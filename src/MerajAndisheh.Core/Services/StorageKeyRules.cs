using System.Text.RegularExpressions;
using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// ساختار کلید ذخیره‌سازی: «files/2026/11/{guid}.pdf» برای خصوصی و «public/2026/11/{guid}.jpg» برای عمومی.
/// کلید همیشه با همین الگوی سخت‌گیرانه ساخته و بررسی می‌شود؛ پس مسیرهایی مثل «..» یا مسیر مطلق
/// هرگز به دیسک نمی‌رسند (جلوگیری از Path Traversal). منطق خالص و بدون دیسک.
/// </summary>
public static class StorageKeyRules
{
    public const string PrivatePrefix = "files";
    public const string PublicPrefix = "public";

    /// <summary>پیشوند نشانی عمومی تصاویر.</summary>
    public const string PublicUrlPrefix = "/media/";

    // [0-9] عمداً به‌جای \d تا ارقام یونیکد دیگر (مثل فارسی) پذیرفته نشود؛
    // \z عمداً به‌جای $ چون $ در .NET قبل از یک «خط جدید» پایانی هم تطبیق می‌دهد
    private static readonly Regex KeyPattern = new(
        "^(files|public)/[0-9]{4}/[0-9]{2}/[0-9a-f]{32}\\.[a-z0-9]{1,10}\\z",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string Build(StorageArea area, DateTime utcNow, Guid id, string extension)
    {
        var prefix = area == StorageArea.Public ? PublicPrefix : PrivatePrefix;
        return $"{prefix}/{utcNow:yyyy}/{utcNow:MM}/{id:N}.{extension}";
    }

    public static bool IsValid(string? key) => key is not null && KeyPattern.IsMatch(key);

    public static bool IsPublic(string? key)
        => key is not null && IsValid(key) && key.StartsWith(PublicPrefix + "/", StringComparison.Ordinal);

    public static string? ExtensionOf(string? key)
        => key is not null && IsValid(key) ? key[(key.LastIndexOf('.') + 1)..] : null;

    /// <summary>
    /// از مسیر درخواست «/media/{path}» کلید عمومی می‌سازد. فقط تصویرِ عمومی با کلید معتبر پذیرفته می‌شود؛
    /// هر چیز دیگر (فایل غیرتصویری، کلید خصوصی، مسیر مشکوک) false می‌دهد و باید ۴۰۴ شود.
    /// </summary>
    public static bool TryGetPublicImageKey(string? relativePath, out string key)
    {
        key = string.Empty;
        if (string.IsNullOrEmpty(relativePath)) return false;

        var candidate = PublicPrefix + "/" + relativePath;
        if (!IsValid(candidate)) return false;

        var extension = ExtensionOf(candidate);
        if (extension is null || !FileTypeRules.IsPublicImage(extension)) return false;

        key = candidate;
        return true;
    }

    /// <summary>نشانی عمومی یک کلید عمومی (مثلاً «/media/2026/11/x.jpg»)، یا null برای کلید خصوصی.</summary>
    public static string? PublicUrlFor(string? key)
        => key is not null && IsPublic(key) ? PublicUrlPrefix + key[(PublicPrefix.Length + 1)..] : null;
}
