using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Home;
using MerajAndisheh.Infrastructure.StaticPages;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Appearance.InfoPages;

/// <summary>
/// مدیریت صفحه‌های ثابت /p/{slug} (کلید layout.manage): درباره‌ی ما، تماس، قوانین، حریم خصوصی و ...
/// متن پیش از ذخیره پاک‌سازی می‌شود؛ صفحه‌هایی که «نمایش در فوتر» دارند در فوتر سایت لینک می‌گیرند.
/// </summary>
[Authorize(Policy = PermissionKeys.Layout)]
public class IndexModel(StaticPageAdminService pages, IStringLocalizer<SharedResource> L) : PageModel
{
    /// <summary>شناسه‌ی صفحه‌ی در حال ویرایش (از نشانی).</summary>
    [BindProperty(SupportsGet = true)]
    public int? Edit { get; set; }

    [BindProperty]
    public StaticPageInput Input { get; set; } = new();

    public IReadOnlyList<StaticPageRow> Items { get; private set; } = [];

    [TempData]
    public string? NoticeKey { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Items = await pages.ListAsync(cancellationToken);

        if (Edit is not null)
        {
            var page = await pages.GetAsync(Edit.Value, cancellationToken);
            if (page is null) return NotFound();

            Input = new StaticPageInput
            {
                Id = page.Id,
                Slug = page.Slug,
                Title = page.Title,
                Body = page.Body,
                ShowInFooter = page.ShowInFooter
            };
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var request = new StaticPageSaveRequest(Input.Id, Input.Slug, Input.Title, Input.Body, Input.ShowInFooter);
        var result = await pages.SaveAsync(request, User.GetUserId() ?? 0, cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, HomeErrorMessages.For(L, result));
            Items = await pages.ListAsync(cancellationToken);
            return Page();
        }

        NoticeKey = "Panel.Home.Saved";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMoveAsync(int id, string? direction, CancellationToken cancellationToken)
    {
        var result = await pages.MoveAsync(id, ReorderRules.ParseDirection(direction), cancellationToken);
        if (!result.Succeeded) ErrorMessage = HomeErrorMessages.For(L, result);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var result = await pages.DeleteAsync(id, User.GetUserId() ?? 0, cancellationToken);

        if (result.Succeeded) NoticeKey = "Panel.Home.Deleted";
        else ErrorMessage = HomeErrorMessages.For(L, result);

        return RedirectToPage();
    }
}
