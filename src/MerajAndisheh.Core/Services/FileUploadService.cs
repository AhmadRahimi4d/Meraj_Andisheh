using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// آپلود امن یک فایل: اعتبارسنجی (FileUploadValidator) و سپس ذخیره با IFileStorage.
/// فایل نامعتبر هرگز روی دیسک نمی‌رسد. مراحل بعدی (فرم محتوا، تصویر شاخص، عکس شخصیت) فقط همین سرویس را صدا می‌زنند.
/// </summary>
public sealed class FileUploadService(IFileStorage storage, IUploadLimitsProvider limitsProvider)
{
    /// <summary>
    /// جریان باید قابل جست‌وجو (Seek) باشد (جریان IFormFile همین‌طور است)، چون ۱۶ بایت اول برای تشخیص امضا
    /// خوانده می‌شود و سپس جریان به ابتدا برمی‌گردد.
    /// </summary>
    public async Task<UploadResult> UploadAsync(
        Stream content,
        string? originalName,
        StorageArea area = StorageArea.Private,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!content.CanSeek) throw new ArgumentException("The upload stream must be seekable.", nameof(content));

        var limits = await limitsProvider.GetAsync(cancellationToken);

        var header = new byte[FileSignatureChecker.HeaderLength];
        content.Position = 0;
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        content.Position = 0;

        var validation = FileUploadValidator.Validate(originalName, content.Length, header.AsSpan(0, read), limits, area);
        if (!validation.IsValid) return new UploadResult(null, validation.Error, validation.LimitMb);

        // نام اصلی بعد از پاک‌سازی نگه داشته می‌شود (در اعتبارسنجی null نبودنش ثابت شده)
        var cleanName = OriginalFileNameRules.Sanitize(originalName)!;
        var key = await storage.SaveAsync(content, cleanName, validation.MimeType!, area, cancellationToken);

        var stored = new StoredFile(key, cleanName, validation.MimeType!, content.Length, validation.Category!.Value, area);
        return new UploadResult(stored, null);
    }
}
