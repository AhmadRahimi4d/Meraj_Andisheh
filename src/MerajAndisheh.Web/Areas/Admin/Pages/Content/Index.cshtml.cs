using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Content;

/// <summary>
/// فهرست محتوا در پنل (کلید content.manage): جستجو در عنوان و نشانی، فیلتر وضعیت، انتشار، بایگانی و بازگرداندن به پیش‌نویس.
/// حذف واقعی وجود ندارد.
/// </summary>
[Authorize(Policy = PermissionKeys.Content)]
public class IndexModel(ContentAdminService content, IStringLocalizer<SharedResource> L) : PageModel
{
    private const int PageSize = 20;

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    /// <summary>فیلتر وضعیت؛ خالی یعنی همه.</summary>
    [BindProperty(SupportsGet = true)]
    public ContentStatus? Status { get; set; }

    /// <summary>شماره‌ی صفحه. (نام «page» برای مسیر Razor Pages رزرو است، پس P گذاشته شد.)</summary>
    [BindProperty(SupportsGet = true)]
    public int P { get; set; } = 1;

    public PagedResult<ContentRow> Result { get; private set; } = new([], 1, PageSize, 0);

    [TempData]
    public string? NoticeKey { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Result = await content.SearchAsync(Q, Status, P, PageSize, cancellationToken);
    }

    public async Task<IActionResult> OnPostPublishAsync(int id, CancellationToken cancellationToken)
    {
        var outcome = await content.PublishAsync(id, User.GetUserId() ?? 0, cancellationToken);

        if (outcome.Succeeded)
        {
            NoticeKey = "Panel.Content.Published";
        }
        else if (outcome.Error is not null)
        {
            ErrorMessage = ContentErrorMessages.For(L, outcome.Error.Value);
        }
        else
        {
            // شرط‌های ناقص انتشار؛ برای کامل‌کردنشان باید به فرم ویرایش رفت
            ErrorMessage = L["Panel.Content.PublishIncomplete"].Value + " "
                + string.Join("؛ ", outcome.Errors.Select(e => ContentErrorMessages.For(L, e)));
        }

        return RedirectToPage(new { q = Q, status = Status, p = P });
    }

    public async Task<IActionResult> OnPostArchiveAsync(int id, CancellationToken cancellationToken)
    {
        var result = await content.ArchiveAsync(id, User.GetUserId() ?? 0, cancellationToken);

        if (result.Succeeded) NoticeKey = "Panel.Content.Archived";
        else ErrorMessage = ContentErrorMessages.For(L, result);

        return RedirectToPage(new { q = Q, status = Status, p = P });
    }

    public async Task<IActionResult> OnPostToDraftAsync(int id, CancellationToken cancellationToken)
    {
        var result = await content.MoveToDraftAsync(id, User.GetUserId() ?? 0, cancellationToken);

        if (result.Succeeded) NoticeKey = "Panel.Content.MovedToDraft";
        else ErrorMessage = ContentErrorMessages.For(L, result);

        return RedirectToPage(new { q = Q, status = Status, p = P });
    }
}
