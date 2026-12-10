using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Home;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Media;
using MerajAndisheh.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Appearance.Slides;

/// <summary>
/// مدیریت اسلایدر اصلی (کلید layout.manage): افزودن، ویرایش (عنوان، زیرعنوان، تصویر، لینک، رده‌ی سنی)،
/// فعال/غیرفعال، جابه‌جایی ترتیب و حذف. تصویر با FileUploadService در محل عمومی ذخیره می‌شود.
/// </summary>
[Authorize(Policy = PermissionKeys.Layout)]
[RequestSizeLimit(UploadHttpLimits.MaxRequestBytes)]
[RequestFormLimits(MultipartBodyLengthLimit = UploadHttpLimits.MaxRequestBytes)]
public class IndexModel(HeroSlideAdminService slides, IAgeGroupCatalog ageGroupCatalog, IStringLocalizer<SharedResource> L) : PageModel
{
    /// <summary>شناسه‌ی اسلایدِ در حال ویرایش (از نشانی).</summary>
    [BindProperty(SupportsGet = true)]
    public int? Edit { get; set; }

    [BindProperty]
    public HeroSlideInput Input { get; set; } = new();

    /// <summary>تصویر تازه (برای اسلاید جدید الزامی؛ در ویرایش اختیاری).</summary>
    [BindProperty]
    public IFormFile? Image { get; set; }

    public IReadOnlyList<HeroSlideRow> Items { get; private set; } = [];

    public IReadOnlyList<AgeGroupOption> AgeGroups { get; private set; } = [];

    public string? CurrentImageUrl { get; private set; }

    [TempData]
    public string? NoticeKey { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadListsAsync(cancellationToken);

        if (Edit is not null)
        {
            var row = await slides.GetAsync(Edit.Value, cancellationToken);
            if (row is null) return NotFound();

            Input = new HeroSlideInput
            {
                Id = row.Id,
                Title = row.Title,
                Subtitle = row.Subtitle,
                LinkUrl = row.LinkUrl,
                AgeGroupIds = row.AgeGroupIds.ToList(),
                IsActive = row.IsActive
            };
            CurrentImageUrl = row.ImageUrl;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        Stream? imageStream = null;
        try
        {
            if (Image is not null && Image.Length > 0) imageStream = Image.OpenReadStream();

            var request = new HeroSlideSaveRequest(
                Input.Id, Input.Title, Input.Subtitle, Input.LinkUrl, Input.AgeGroupIds, Input.IsActive, imageStream, Image?.FileName);
            var result = await slides.SaveAsync(request, User.GetUserId() ?? 0, cancellationToken);

            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, HomeErrorMessages.For(L, result));
                await ReloadAsync(cancellationToken);
                return Page();
            }
        }
        finally
        {
            if (imageStream is not null) await imageStream.DisposeAsync();
        }

        NoticeKey = "Panel.Home.Saved";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id, bool active, CancellationToken cancellationToken)
    {
        var result = await slides.SetActiveAsync(id, active, cancellationToken);

        if (result.Succeeded) NoticeKey = "Panel.Home.Saved";
        else ErrorMessage = HomeErrorMessages.For(L, result);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMoveAsync(int id, string? direction, CancellationToken cancellationToken)
    {
        var result = await slides.MoveAsync(id, ReorderRules.ParseDirection(direction), cancellationToken);
        if (!result.Succeeded) ErrorMessage = HomeErrorMessages.For(L, result);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var result = await slides.DeleteAsync(id, User.GetUserId() ?? 0, cancellationToken);

        if (result.Succeeded) NoticeKey = "Panel.Home.Deleted";
        else ErrorMessage = HomeErrorMessages.For(L, result);

        return RedirectToPage();
    }

    private async Task LoadListsAsync(CancellationToken cancellationToken)
    {
        Items = await slides.ListAsync(cancellationToken);
        AgeGroups = await ageGroupCatalog.GetActiveAsync(cancellationToken);
    }

    private async Task ReloadAsync(CancellationToken cancellationToken)
    {
        await LoadListsAsync(cancellationToken);

        if (Input.Id is not null)
        {
            CurrentImageUrl = (await slides.GetAsync(Input.Id.Value, cancellationToken))?.ImageUrl;
        }
    }
}
