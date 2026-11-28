namespace MerajAndisheh.Core.Services;

/// <summary>
/// دلیل رد شدن آپلود (بخش ۳.۴). فقط کد است؛ متن فارسی هر کد از فایل resx می‌آید
/// با کلید Panel.Upload.Error.{نام کد}.
/// </summary>
public enum UploadError
{
    EmptyFile = 1,
    InvalidName,
    ExtensionNotAllowed,
    ExtensionForbidden,
    SignatureMismatch,
    TooLarge,
    PublicRequiresImage
}
