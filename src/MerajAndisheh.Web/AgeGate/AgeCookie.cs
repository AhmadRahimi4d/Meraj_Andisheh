namespace MerajAndisheh.Web.AgeGate;

/// <summary>کوکی رده‌ی سنی بازدیدکننده (بخش ۳.۱): ma_age، یک سال، مقدار = کلید رده (child/teen/youth/adult).</summary>
public static class AgeCookie
{
    public const string Name = "ma_age";

    public static string? Read(HttpRequest request)
        => request.Cookies.TryGetValue(Name, out var value) ? value : null;

    public static void Write(HttpResponse response, string ageGroupKey, bool isHttps)
    {
        response.Cookies.Append(Name, ageGroupKey, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            Path = "/",
            HttpOnly = true,          // فقط سرور می‌خواند؛ تم از سمت سرور رندر می‌شود
            SameSite = SameSiteMode.Lax,
            Secure = isHttps,
            IsEssential = true        // تنظیم ظاهر است، نه ردیابی
        });
    }
}
