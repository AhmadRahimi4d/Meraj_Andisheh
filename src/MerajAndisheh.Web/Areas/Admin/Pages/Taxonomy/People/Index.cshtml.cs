using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Taxonomy;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Media;
using MerajAndisheh.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Taxonomy.People;

/// <summary>
/// مدیریت شخصیت‌ها (کلید taxonomy.manage): جستجو، افزودن، ویرایش (نام، توضیح، عکس) و حذف (فقط شخصیتِ بدون محتوا).
/// عکس با FileUploadService مرحله‌ی ۷ در محل عمومی ذخیره می‌شود و از /media نمایش داده می‌شود.
/// </summary>
[Authorize(Policy = PermissionKeys.Taxonomy)]
[RequestSizeLimit(UploadHttpLimits.MaxRequestBytes)]
[RequestFormLimits(MultipartBodyLengthLimit = UploadHttpLimits.MaxRequestBytes)]
public class IndexModel(PersonAdminService people, IStringLocalizer<SharedResource> L) : PageModel
{
    private const int PageSize = 20;

    /// <summary>شناسه‌ی شخصیتِ در حال ویرایش (از نشانی).</summary>
    [BindProperty(SupportsGet = true)]
    public int? Edit { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    /// <summary>شماره‌ی صفحه. (نام «page» برای مسیر Razor Pages رزرو است، پس P گذاشته شد.)</summary>
    [BindProperty(SupportsGet = true)]
    public int P { get; set; } = 1;

    [BindProperty]
    public PersonInput Input { get; set; } = new();

    /// <summary>عکس تازه (اختیاری).</summary>
    [BindProperty]
    public IFormFile? Photo { get; set; }

    public PagedResult<PersonRow> Result { get; private set; } = new([], 1, PageSize, 0);

    /// <summary>نشانی عکس فعلیِ شخصیتِ در حال ویرایش (برای نمایش و گزینه‌ی برداشتن).</summary>
    public string? CurrentPhotoUrl { get; private set; }

    [TempData]
    public string? NoticeKey { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Result = await people.SearchAsync(Q, P, PageSize, cancellationToken);

        if (Edit is not null)
        {
            var row = await people.GetAsync(Edit.Value, cancellationToken);
            if (row is null) return NotFound();

            Input = new PersonInput { Id = row.Id, Name = row.Name, Bio = row.Bio };
            CurrentPhotoUrl = row.PhotoUrl;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        Stream? photoStream = null;
        try
        {
            if (Photo is not null && Photo.Length > 0) photoStream = Photo.OpenReadStream();

            var request = new PersonSaveRequest(Input.Id, Input.Name, Input.Bio, photoStream, Photo?.FileName, Input.RemovePhoto);
            var result = await people.SaveAsync(request, User.GetUserId() ?? 0, cancellationToken);

            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, TaxonomyErrorMessages.For(L, result));
                await ReloadAsync(cancellationToken);
                return Page();
            }
        }
        finally
        {
            if (photoStream is not null) await photoStream.DisposeAsync();
        }

        NoticeKey = "Panel.Taxonomy.Saved";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var result = await people.DeleteAsync(id, User.GetUserId() ?? 0, cancellationToken);

        if (result.Succeeded) NoticeKey = "Panel.Taxonomy.Deleted";
        else ErrorMessage = TaxonomyErrorMessages.For(L, result);

        return RedirectToPage(new { q = Q, p = P });
    }

    private async Task ReloadAsync(CancellationToken cancellationToken)
    {
        Result = await people.SearchAsync(Q, P, PageSize, cancellationToken);

        if (Input.Id is not null)
        {
            CurrentPhotoUrl = (await people.GetAsync(Input.Id.Value, cancellationToken))?.PhotoUrl;
        }
    }
}
