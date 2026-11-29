using MerajAndisheh.Core.Domain;
using MerajAndisheh.Infrastructure.Taxonomy;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Taxonomy.Topics;

/// <summary>
/// مدیریت موضوعات درختی (کلید taxonomy.manage): فهرست درخت، افزودن، ویرایش، تغییر والد (لیست انتخاب)، ترتیب،
/// فعال/غیرفعال و حذف. با «?edit=شناسه» فرم بالای صفحه حالت ویرایش می‌گیرد.
/// </summary>
[Authorize(Policy = PermissionKeys.Taxonomy)]
public class IndexModel(TopicAdminService topics, IStringLocalizer<SharedResource> L) : PageModel
{
    /// <summary>شناسه‌ی موضوعِ در حال ویرایش (از نشانی).</summary>
    [BindProperty(SupportsGet = true)]
    public int? Edit { get; set; }

    [BindProperty]
    public TopicInput Input { get; set; } = new();

    public IReadOnlyList<TopicRow> Rows { get; private set; } = [];

    /// <summary>والدهای قابل انتخاب (هنگام ویرایش، خودِ موضوع و نوادگانش نیستند).</summary>
    public IReadOnlyList<TopicRow> ParentOptions { get; private set; } = [];

    [TempData]
    public string? NoticeKey { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(Edit, cancellationToken);

        if (Edit is not null)
        {
            var row = Rows.FirstOrDefault(r => r.Id == Edit.Value);
            if (row is null) return NotFound();

            Input = new TopicInput
            {
                Id = row.Id,
                ParentId = row.ParentId,
                Name = row.Name,
                Icon = row.Icon,
                SortOrder = row.SortOrder,
                IsActive = row.IsActive
            };
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var request = new TopicSaveRequest(Input.Id, Input.ParentId, Input.Name, Input.Icon, Input.SortOrder ?? 0, Input.IsActive);
        var result = await topics.SaveAsync(request, User.GetUserId() ?? 0, cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, TaxonomyErrorMessages.For(L, result));
            await LoadAsync(Input.Id, cancellationToken);
            return Page();
        }

        NoticeKey = "Panel.Taxonomy.Saved";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id, bool active, CancellationToken cancellationToken)
    {
        var result = await topics.SetActiveAsync(id, active, User.GetUserId() ?? 0, cancellationToken);

        if (result.Succeeded) NoticeKey = active ? "Panel.Taxonomy.Activated" : "Panel.Taxonomy.Deactivated";
        else ErrorMessage = TaxonomyErrorMessages.For(L, result);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var result = await topics.DeleteAsync(id, User.GetUserId() ?? 0, cancellationToken);

        if (result.Succeeded) NoticeKey = "Panel.Taxonomy.Deleted";
        else ErrorMessage = TaxonomyErrorMessages.For(L, result);

        return RedirectToPage();
    }

    private async Task LoadAsync(int? editingId, CancellationToken cancellationToken)
    {
        Rows = await topics.ListAsync(cancellationToken);
        ParentOptions = await topics.ParentOptionsAsync(editingId, cancellationToken);
    }
}
