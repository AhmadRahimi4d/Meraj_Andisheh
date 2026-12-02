using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.AgeGate;

namespace MerajAndisheh.Web.Theming;

/// <summary>
/// مرحله‌ی ۱۱: تم بر پایه‌ی رده‌ی سنی (ThemeRules). اولویت: رده‌ی انتخاب‌شده، سپس (فقط در توسعه و وقتی رده‌ای
/// انتخاب نشده) ?theme=playful|modern|editorial، سپس تم پیش‌فرض «رسمی».
/// </summary>
public sealed class ThemeResolver(IWebHostEnvironment environment, IAgeContextAccessor ageContexts) : IThemeResolver
{
    public async Task<string> ResolveAsync(HttpContext context)
    {
        var age = await ageContexts.GetAsync(context);

        string? developmentOverride = null;
        if (environment.IsDevelopment() && context.Request.Query.TryGetValue("theme", out var requested))
        {
            developmentOverride = requested.ToString();
        }

        return ThemeRules.Resolve(age.HasChosen ? age.Current?.ThemeKey : null, developmentOverride);
    }

    // نسخه‌ی همگام مرحله‌ی ۲ (کامنت شد؛ جایگزین: ResolveAsync بالا)
    // public string Resolve(HttpContext context)
    // {
    //     if (environment.IsDevelopment() && context.Request.Query.TryGetValue("theme", out var requested))
    //     {
    //         return ThemeCatalog.Normalize(requested.ToString());
    //     }
    //
    //     return ThemeCatalog.Default;
    // }
}
