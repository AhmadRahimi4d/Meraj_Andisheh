using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Pages.Info;

/// <summary>
/// صفحه‌ی ثابت (/p/{slug}): درباره‌ی ما، تماس، قوانین، حریم خصوصی و ... (مرحله‌ی ۱۸).
/// متن هنگام ذخیره پاک‌سازی می‌شود؛ برای اطمینان بیشتر هنگام نمایش هم دوباره پاک‌سازی می‌شود.
/// </summary>
public class ShowModel(IStaticPageService staticPages, IContentHtmlSanitizer sanitizer) : PageModel
{
    public StaticPageView PageView { get; private set; } = null!;

    public string SafeBody { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken cancellationToken)
    {
        var page = await staticPages.GetBySlugAsync(slug, cancellationToken);
        if (page is null) return NotFound();

        PageView = page;
        SafeBody = sanitizer.Sanitize(page.Body);
        return Page();
    }
}
