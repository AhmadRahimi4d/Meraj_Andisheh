using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// پسوندهای مجاز آپلود و نوع (MIME) هرکدام (جدول ۳.۴ سند) و فهرست پسوندهای ممنوع. منطق خالص و بدون دیسک.
/// نوع فایل همیشه از روی پسوندِ تأییدشده تعیین می‌شود، نه از چیزی که مرورگر ادعا می‌کند.
/// </summary>
public static class FileTypeRules
{
    private sealed record Entry(UploadCategory Category, string MimeType);

    private static readonly Dictionary<string, Entry> Allowed = new(StringComparer.Ordinal)
    {
        ["mp4"] = new(UploadCategory.Video, "video/mp4"),
        ["webm"] = new(UploadCategory.Video, "video/webm"),
        ["mp3"] = new(UploadCategory.Audio, "audio/mpeg"),
        ["m4a"] = new(UploadCategory.Audio, "audio/mp4"),
        ["ogg"] = new(UploadCategory.Audio, "audio/ogg"),
        ["png"] = new(UploadCategory.Image, "image/png"),
        ["jpg"] = new(UploadCategory.Image, "image/jpeg"),
        ["jpeg"] = new(UploadCategory.Image, "image/jpeg"),
        ["webp"] = new(UploadCategory.Image, "image/webp"),
        ["pdf"] = new(UploadCategory.Document, "application/pdf"),
        ["doc"] = new(UploadCategory.Document, "application/msword"),
        ["docx"] = new(UploadCategory.Document, "application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
        ["xlsx"] = new(UploadCategory.Document, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),
        ["ppt"] = new(UploadCategory.Presentation, "application/vnd.ms-powerpoint"),
        ["pptx"] = new(UploadCategory.Presentation, "application/vnd.openxmlformats-officedocument.presentationml.presentation"),
        ["zip"] = new(UploadCategory.Archive, "application/zip"),
    };

    /// <summary>فایل‌های اجرایی و اسکریپتی (و مشابه) که هرگز پذیرفته نمی‌شوند (بخش ۳.۴).</summary>
    private static readonly HashSet<string> Forbidden = new(StringComparer.Ordinal)
    {
        "exe", "bat", "cmd", "com", "scr", "ps1", "psm1", "vbs", "vbe", "js", "mjs", "jse", "wsf", "wsh",
        "msi", "msp", "dll", "sys", "jar", "lnk", "reg", "cpl", "hta", "sh", "bash", "py", "pl", "rb",
        "php", "asp", "aspx", "cshtml", "razor", "jsp", "html", "htm", "xhtml", "svg", "xml", "xsl", "swf",
    };

    /// <summary>پسوندهای تصویری مجاز برای محل عمومی (تصویر شاخص). svg عمداً نیست چون می‌تواند اسکریپت داشته باشد.</summary>
    public static IReadOnlyList<string> PublicImageExtensions { get; } = ["png", "jpg", "jpeg", "webp"];

    /// <summary>پسوند کوچک‌شده و بدون نقطه از آخرین بخش نام، یا null اگر پسوند نداشته باشد.</summary>
    public static string? NormalizeExtension(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;

        var dot = fileName.LastIndexOf('.');
        if (dot < 0 || dot == fileName.Length - 1) return null;

        var ext = fileName[(dot + 1)..].Trim().ToLowerInvariant();
        return ext.Length == 0 ? null : ext;
    }

    public static bool IsForbidden(string extension) => Forbidden.Contains(extension);

    public static bool IsAllowed(string extension) => Allowed.ContainsKey(extension);

    public static bool IsPublicImage(string extension) => PublicImageExtensions.Contains(extension);

    public static bool TryGet(string extension, out UploadCategory category, out string mimeType)
    {
        if (Allowed.TryGetValue(extension, out var entry))
        {
            category = entry.Category;
            mimeType = entry.MimeType;
            return true;
        }

        category = default;
        mimeType = string.Empty;
        return false;
    }

    /// <summary>نوع MIME پسوند مجاز، یا application/octet-stream برای ناشناخته.</summary>
    public static string MimeTypeFor(string extension)
        => Allowed.TryGetValue(extension, out var entry) ? entry.MimeType : "application/octet-stream";

    /// <summary>همه‌ی پسوندهای مجاز آپلود (برای نمایش و تست).</summary>
    public static IReadOnlyCollection<string> AllowedExtensions => Allowed.Keys;
}
