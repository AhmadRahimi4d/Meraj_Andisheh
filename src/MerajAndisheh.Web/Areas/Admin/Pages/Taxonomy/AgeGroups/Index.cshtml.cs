using MerajAndisheh.Core.Domain;
using MerajAndisheh.Infrastructure.Taxonomy;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Taxonomy.AgeGroups;

/// <summary>
/// ویرایش رده‌های سنی (کلید taxonomy.manage): نام، بازه‌ی سنی، تم، ترتیب و فعال/غیرفعال.
/// رده‌ی جدید ساخته یا حذف نمی‌شود. تغییر بازه در همان لحظه در سیستم اعمال می‌شود.
/// </summary>
[Authorize(Policy = PermissionKeys.Taxonomy)]
public class IndexModel(AgeGroupAdminService ageGroups, IStringLocalizer<SharedResource> L) : PageModel
{
    /// <summary>شناسه‌ی رده‌ی در حال ویرایش (از نشانی).</summary>
    [BindProperty(SupportsGet = true)]
    public int? Edit { get; set; }

    [BindProperty]
    public AgeGroupInput Input { get; set; } = new();

    public IReadOnlyList<AgeGroupRow> Rows { get; private set; } = [];

    /// <summary>کلید ثابت رده‌ی در حال ویرایش (فقط برای نمایش).</summary>
    public string? EditingKey => Rows.FirstOrDefault(r => r.Id == Input.Id)?.Key;

    [TempData]
    public string? NoticeKey { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Rows = await ageGroups.ListAsync(cancellationToken);

        if (Edit is not null)
        {
            var row = Rows.FirstOrDefault(r => r.Id == Edit.Value);
            if (row is null) return NotFound();

            Input = new AgeGroupInput
            {
                Id = row.Id,
                Name = row.Name,
                MinAge = row.MinAge,
                MaxAge = row.MaxAge,
                ThemeKey = row.ThemeKey,
                SortOrder = row.SortOrder,
                IsActive = row.IsActive
            };
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var request = new AgeGroupSaveRequest(
            Input.Id, Input.Name, Input.MinAge ?? 0, Input.MaxAge, Input.ThemeKey, Input.SortOrder ?? 0, Input.IsActive);

        var result = await ageGroups.SaveAsync(request, User.GetUserId() ?? 0, cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, TaxonomyErrorMessages.For(L, result));
            Rows = await ageGroups.ListAsync(cancellationToken);
            return Page();
        }

        NoticeKey = "Panel.Taxonomy.Saved";
        return RedirectToPage();
    }
}
