using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.Modules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Requests;

/// <summary>
/// فهرست درخواست‌های محتوا در پنل (کلید requests.manage، پشت ماژول ContentRequests).
/// فیلتر وضعیت (ثبت‌شده پیش‌فرض)، جستجو در عنوان و صفحه‌بندی. ثبت‌شده‌ها قدیمی‌ترین اول (نوبتی).
/// </summary>
[Authorize(Policy = PermissionKeys.Requests)]
[RequireFeature(FeatureKeys.ContentRequests)]
public class IndexModel(IContentRequestAdminService requests) : PageModel
{
    private const int PageSize = 20;

    /// <summary>submitted (پیش‌فرض)، inprogress، done، rejected یا all.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    /// <summary>جستجو در عنوان درخواست.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    /// <summary>شماره‌ی صفحه. (نام «page» برای مسیر Razor Pages رزرو است.)</summary>
    [BindProperty(SupportsGet = true)]
    public int P { get; set; } = 1;

    public PagedResult<ContentRequestAdminRow> Result { get; private set; } = new([], 1, PageSize, 0);

    public int SubmittedCount { get; private set; }

    /// <summary>کلید فیلتر تحلیل‌شده: وضعیت یا «all».</summary>
    public string FilterKey { get; private set; } = ContentRequestRules.StatusKey(ContentRequestStatus.Submitted);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        ContentRequestStatus? filter;
        if (string.Equals(Status?.Trim(), "all", StringComparison.OrdinalIgnoreCase))
        {
            filter = null;
            FilterKey = "all";
        }
        else if (ContentRequestRules.TryParseStatus(Status, out var parsed))
        {
            filter = parsed;
            FilterKey = ContentRequestRules.StatusKey(parsed);
        }
        else
        {
            filter = ContentRequestStatus.Submitted;
            FilterKey = ContentRequestRules.StatusKey(ContentRequestStatus.Submitted);
        }

        Result = await requests.GetListAsync(filter, Q, P, PageSize, cancellationToken);
        SubmittedCount = await requests.CountSubmittedAsync(cancellationToken);
    }
}
