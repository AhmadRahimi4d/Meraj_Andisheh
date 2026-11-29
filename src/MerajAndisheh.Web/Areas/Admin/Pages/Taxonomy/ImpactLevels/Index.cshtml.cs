using MerajAndisheh.Core.Domain;
using MerajAndisheh.Infrastructure.Taxonomy;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Taxonomy.ImpactLevels;

/// <summary>مدیریت سطوح میزان اثرگذاری (کلید taxonomy.manage): افزودن، ویرایش، ترتیب و حذف (فقط سطحِ بدون محتوا).</summary>
[Authorize(Policy = PermissionKeys.Taxonomy)]
public class IndexModel(ImpactLevelAdminService levels, IStringLocalizer<SharedResource> L) : PageModel
{
    /// <summary>شناسه‌ی سطحِ در حال ویرایش (از نشانی).</summary>
    [BindProperty(SupportsGet = true)]
    public int? Edit { get; set; }

    [BindProperty]
    public ImpactLevelInput Input { get; set; } = new();

    public IReadOnlyList<ImpactLevelRow> Rows { get; private set; } = [];

    [TempData]
    public string? NoticeKey { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Rows = await levels.ListAsync(cancellationToken);

        if (Edit is not null)
        {
            var row = Rows.FirstOrDefault(r => r.Id == Edit.Value);
            if (row is null) return NotFound();

            Input = new ImpactLevelInput { Id = row.Id, Name = row.Name, SortOrder = row.SortOrder };
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var request = new ImpactLevelSaveRequest(Input.Id, Input.Name, Input.SortOrder ?? 0);
        var result = await levels.SaveAsync(request, User.GetUserId() ?? 0, cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, TaxonomyErrorMessages.For(L, result));
            Rows = await levels.ListAsync(cancellationToken);
            return Page();
        }

        NoticeKey = "Panel.Taxonomy.Saved";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var result = await levels.DeleteAsync(id, User.GetUserId() ?? 0, cancellationToken);

        if (result.Succeeded) NoticeKey = "Panel.Taxonomy.Deleted";
        else ErrorMessage = TaxonomyErrorMessages.For(L, result);

        return RedirectToPage();
    }
}
