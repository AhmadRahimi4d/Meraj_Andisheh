using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// قواعد پذیرش آپلود (بخش ۳.۴): پسوند مجاز، رد فایل‌های اجرایی و اسکریپتی، فایل خالی، سقف حجم و امضای واقعی.
/// منطق خالص و بدون دیسک؛ ترتیب بررسی: نام و پسوند، محل عمومی، خالی، حجم، امضا.
/// </summary>
public static class FileUploadValidator
{
    public static UploadValidationResult Validate(
        string? originalName,
        long length,
        ReadOnlySpan<byte> header,
        UploadLimits limits,
        StorageArea area)
    {
        var name = OriginalFileNameRules.Sanitize(originalName);
        if (name is null) return UploadValidationResult.Fail(UploadError.InvalidName);

        var extension = FileTypeRules.NormalizeExtension(name);
        if (extension is null) return UploadValidationResult.Fail(UploadError.ExtensionNotAllowed);

        if (FileTypeRules.IsForbidden(extension)) return UploadValidationResult.Fail(UploadError.ExtensionForbidden);

        if (!FileTypeRules.TryGet(extension, out var category, out var mimeType))
            return UploadValidationResult.Fail(UploadError.ExtensionNotAllowed);

        // محل عمومی فقط تصویر می‌پذیرد (تصویر شاخص)
        if (area == StorageArea.Public && !FileTypeRules.IsPublicImage(extension))
            return UploadValidationResult.Fail(UploadError.PublicRequiresImage);

        if (length <= 0) return UploadValidationResult.Fail(UploadError.EmptyFile);

        if (length > limits.MaxBytesFor(category))
            return UploadValidationResult.Fail(UploadError.TooLarge, limits.MaxMbFor(category));

        if (!FileSignatureChecker.Matches(extension, header))
            return UploadValidationResult.Fail(UploadError.SignatureMismatch);

        return UploadValidationResult.Ok(category, extension, mimeType);
    }
}
