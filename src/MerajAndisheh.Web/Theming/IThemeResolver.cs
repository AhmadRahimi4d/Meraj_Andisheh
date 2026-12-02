namespace MerajAndisheh.Web.Theming;

/// <summary>تعیین تم فعلی صفحه (مقدار data-theme روی تگ html).</summary>
public interface IThemeResolver
{
    // مرحله‌ی ۱۱: تم به رده‌ی سنی (دیتابیس) وابسته شد؛ پس غیرهمگام است. نسخه‌ی همگام مرحله‌ی ۲ کامنت شد.
    // string Resolve(HttpContext context);

    Task<string> ResolveAsync(HttpContext context);
}
