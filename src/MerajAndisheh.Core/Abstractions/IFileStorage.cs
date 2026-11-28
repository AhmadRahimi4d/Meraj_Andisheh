using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>
/// ذخیره‌ی فایل (بخش ۷.۲ سند). بقیه‌ی برنامه فقط با «کلید» (StorageKey) کار می‌کند، نه مسیر دیسک؛
/// پس جابه‌جایی به S3 (مرحله‌ی ۲۸) فقط پیاده‌سازی را عوض می‌کند.
/// این لایه فقط ذخیره می‌کند؛ اعتبارسنجی نوع، امضا و حجم کار FileUploadService است و باید پیش از ذخیره انجام شود.
/// </summary>
public interface IFileStorage
{
    /// <summary>
    /// فایل را ذخیره می‌کند و کلید آن را برمی‌گرداند. نام روی دیسک GUID تصادفی است و نام اصلی هرگز در مسیر نمی‌آید.
    /// contentType برای پیاده‌سازی S3 (فراداده) نگه داشته شده و نسخه‌ی محلی از آن استفاده نمی‌کند.
    /// </summary>
    Task<string> SaveAsync(Stream content, string originalName, string contentType,
        StorageArea area = StorageArea.Private, CancellationToken cancellationToken = default);

    /// <summary>جریان خواندنی فایل. اگر فایل نباشد FileNotFoundException می‌دهد.</summary>
    Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>حذف فایل؛ اگر وجود نداشته باشد خطا نمی‌دهد.</summary>
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);
}
