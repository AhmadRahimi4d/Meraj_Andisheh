namespace MerajAndisheh.Core.Services;

/// <summary>
/// هر دانلود موفق یک رویداد است، نه هر درخواست HTTP. مرورگر برای ادامه‌ی دانلود قطع‌شده با Range از وسط فایل می‌خواهد؛
/// آن درخواست‌ها دانلود تازه نیستند. فقط درخواست بدون Range یا Range که از بایت صفر شروع می‌شود «شروع دانلود» است.
/// </summary>
public static class DownloadCountingRules
{
    public static bool IsStartOfDownload(string? rangeHeader)
    {
        if (string.IsNullOrWhiteSpace(rangeHeader)) return true;

        var value = rangeHeader.Trim();
        if (!value.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase)) return true;

        var first = value["bytes=".Length..].Split(',')[0].Trim();
        return first.StartsWith("0-", StringComparison.Ordinal);
    }
}
