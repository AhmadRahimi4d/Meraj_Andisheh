using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Taxonomy;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Taxonomy.Tags;

/// <summary>مدیریت برچسب‌ها (کلید taxonomy.manage): جستجو، افزودن، ویرایش و حذف (فقط برچسبِ بدون محتوا).</summary>
[Authorize(Policy = PermissionKeys.Taxonomy)]
public class IndexModel(TagAdminService tags, IStringLocalizer<SharedResource> L) : PageModel
{
    private const int PageSize = 20;

    /// <summary>شناسه‌ی برچسبِ در حال ویرایش (از نشانی).</summary>
    [BindProperty(SupportsGet = true)]
    public int? Edit { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    /// <summary>شماره‌ی صفحه. (نام «page» برای مسیر Razor Pages رزرو است، پس P گذاشته شد.)</summary>
    [BindProperty(SupportsGet = true)]
    public int P { get; set; } = 1;

    [BindProperty]
    public TagInput Input { get; set; } = new();

    public PagedResult<TagRow> Result { get; private set; } = new([], 1, PageSize, 0);

    [TempData]
    public string? NoticeKey { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Result = await tags.SearchAsync(Q, P, PageSize, cancellationToken);

        if (Edit is not null)
        {
            var row = await tags.GetAsync(Edit.Value, cancellationToken);
            if (row is null) return NotFound();

            Input = new TagInput { Id = row.Id, Name = row.Name };
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var result = await tags.SaveAsync(new TagSaveRequest(Input.Id, Input.Name), User.GetUserId() ?? 0, cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, TaxonomyErrorMessages.For(L, result));
            Result = await tags.SearchAsync(Q, P, PageSize, cancellationToken);
            return Page();
        }

        NoticeKey = "Panel.Taxonomy.Saved";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var result = await tags.DeleteAsync(id, User.GetUserId() ?? 0, cancellationToken);

        if (result.Succeeded) NoticeKey = "Panel.Taxonomy.Deleted";
        else ErrorMessage = TaxonomyErrorMessages.For(L, result);

        return RedirectToPage(new { q = Q, p = P });
    }
}
