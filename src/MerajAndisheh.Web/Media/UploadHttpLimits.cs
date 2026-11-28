namespace MerajAndisheh.Web.Media;

/// <summary>
/// سقف اندازه‌ی درخواست آپلود در سطح HTTP (Kestrel پیش‌فرض ۳۰ مگابایت و فرم چندبخشی ۱۲۸ مگابایت است).
/// این عدد فقط سقف فنی است: بالاترین مقداری که تنظیمات اجازه می‌دهد (۵۰۰۰ مگابایت) به‌علاوه‌ی حاشیه.
/// سقف واقعی هر دسته از تنظیمات سایت (Upload.MaxVideoMb و Upload.MaxOtherMb) می‌آید و در FileUploadService اعمال می‌شود.
/// پشت IIS سقف maxAllowedContentLength هم باید در مرحله‌ی ۲۲ هماهنگ شود.
/// </summary>
public static class UploadHttpLimits
{
    public const long MaxRequestBytes = 5_100L * 1024 * 1024;
}
