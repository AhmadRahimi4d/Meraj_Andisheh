namespace MerajAndisheh.Web.Visitors;

/// <summary>
/// کوکی شناسه‌ی بازدیدکننده (بخش ۳.۹): ma_vid، یک شناسه‌ی تصادفی (GUID)، یک سال، HttpOnly.
/// برای همه‌ی بازدیدکننده‌ها (واردشده یا نه) ساخته می‌شود و فقط برای شمارش بازدید و آمار به کار می‌رود.
/// </summary>
public static class VisitorCookie
{
    public const string Name = "ma_vid";

    /// <summary>شناسه‌ی موجود را می‌خواند؛ اگر نبود یا نامعتبر بود شناسه‌ی تازه می‌سازد و در پاسخ می‌نویسد.</summary>
    public static Guid GetOrCreate(HttpContext context)
    {
        if (context.Request.Cookies.TryGetValue(Name, out var value)
            && Guid.TryParse(value, out var existing)
            && existing != Guid.Empty)
        {
            return existing;
        }

        var created = Guid.NewGuid();
        context.Response.Cookies.Append(Name, created.ToString("N"), new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            Path = "/",
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps
        });

        return created;
    }
}
