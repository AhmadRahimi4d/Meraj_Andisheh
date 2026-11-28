namespace MerajAndisheh.Infrastructure.Storage;

/// <summary>
/// تنظیمات ذخیره‌سازی فایل (بخش «Storage» در appsettings).
/// RootPath پوشه‌ی ریشه‌ی فایل‌هاست؛ باید مسیر مطلق و خارج از پوشه‌ی پروژه و خارج از wwwroot باشد
/// تا فایل‌ها وارد Git نشوند و مستقیم قابل دسترس نباشند.
/// </summary>
public sealed class FileStorageOptions
{
    public const string SectionName = "Storage";

    public string RootPath { get; set; } = string.Empty;
}
