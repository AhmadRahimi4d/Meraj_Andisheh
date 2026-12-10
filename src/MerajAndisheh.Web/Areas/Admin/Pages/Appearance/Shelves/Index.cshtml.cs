using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Home;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Appearance.Shelves;

/// <summary>
/// مدیریت قفسه‌های صفحه‌ی اصلی (کلید layout.manage): افزودن، ویرایش، نمایان/پنهان، جابه‌جایی ترتیب و حذف.
/// تغییر ترتیب و پنهان‌کردن فوراً روی صفحه‌ی اصلی اثر می‌گذارد.
/// </summary>
[Authorize(Policy = PermissionKeys.Layout)]
public class IndexModel(HomeShelfAdminService shelves, ITopicCatalog topicCatalog, IStringLocalizer<SharedResource> L) : PageModel
{
    /// <summary>شناسه‌ی قفسه‌ی در حال ویرایش (از نشانی).</summary>
    [BindProperty(SupportsGet = true)]
    public int? Edit { get; set; }

    [BindProperty]
    public HomeShelfInput Input { get; set; } = new();

    public IReadOnlyList<HomeShelfRow> Items { get; private set; } = [];

    /// <summary>موضوع‌های فعال (به‌صورت درخت تخت‌شده) برای انتخاب در قفسه‌ی ByTopic.</summary>
    public IReadOnlyList<TopicTreeEntry> Topics { get; private set; } = [];

    [TempData]
    public string? NoticeKey { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadListsAsync(cancellationToken);

        if (Edit is not null)
        {
            var row = await shelves.GetAsync(Edit.Value, cancellationToken);
            if (row is null) return NotFound();

            Input = new HomeShelfInput
            {
                Id = row.Id,
                Title = row.Title,
                Type = row.Type,
                TopicId = row.TopicId,
                IsVisible = row.IsVisible
            };
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var request = new HomeShelfSaveRequest(Input.Id, Input.Title, Input.Type, Input.TopicId, Input.IsVisible);
        var result = await shelves.SaveAsync(request, User.GetUserId() ?? 0, cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, HomeErrorMessages.For(L, result));
            await LoadListsAsync(cancellationToken);
            return Page();
        }

        NoticeKey = "Panel.Home.Saved";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id, bool visible, CancellationToken cancellationToken)
    {
        var result = await shelves.SetVisibleAsync(id, visible, cancellationToken);

        if (result.Succeeded) NoticeKey = "Panel.Home.Saved";
        else ErrorMessage = HomeErrorMessages.For(L, result);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMoveAsync(int id, string? direction, CancellationToken cancellationToken)
    {
        var result = await shelves.MoveAsync(id, ReorderRules.ParseDirection(direction), cancellationToken);
        if (!result.Succeeded) ErrorMessage = HomeErrorMessages.For(L, result);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var result = await shelves.DeleteAsync(id, User.GetUserId() ?? 0, cancellationToken);

        if (result.Succeeded) NoticeKey = "Panel.Home.Deleted";
        else ErrorMessage = HomeErrorMessages.For(L, result);

        return RedirectToPage();
    }

    private async Task LoadListsAsync(CancellationToken cancellationToken)
    {
        Items = await shelves.ListAsync(cancellationToken);
        Topics = (await topicCatalog.GetTreeAsync(cancellationToken)).Entries;
    }
}
