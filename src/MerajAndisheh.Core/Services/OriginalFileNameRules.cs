namespace MerajAndisheh.Core.Services;

/// <summary>
/// پاک‌سازی نام اصلی فایل پیش از نگهداری در دیتابیس (ContentFile.OriginalFileName، حداکثر ۲۶۰ نویسه).
/// نام فقط برای نمایش و نام فایل دانلودی است و هرگز در مسیر دیسک نمی‌آید.
/// </summary>
public static class OriginalFileNameRules
{
    public const int MaxLength = 260;

    /// <summary>
    /// مسیر (پوشه‌ها) و نویسه‌های کنترلی را برمی‌دارد و در صورت لزوم کوتاه می‌کند (پسوند حفظ می‌شود).
    /// اگر چیزی باقی نماند null برمی‌گرداند.
    /// </summary>
    public static string? Sanitize(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;

        // مرورگرها گاهی مسیر کامل می‌فرستند: فقط بخش آخر
        var lastSeparator = fileName.LastIndexOfAny(['/', '\\']);
        var name = lastSeparator >= 0 ? fileName[(lastSeparator + 1)..] : fileName;

        name = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (name.Length == 0 || name == "." || name == "..") return null;

        if (name.Length <= MaxLength) return name;

        var dot = name.LastIndexOf('.');
        var extension = dot > 0 && name.Length - dot <= 11 ? name[dot..] : string.Empty;
        return name[..(MaxLength - extension.Length)] + extension;
    }
}
