using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Modules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Comments;

/// <summary>
/// صف و فهرست نظرها (کلید comments.moderate، پشت ماژول Comments): تأیید، پنهان‌کردن و حذف واقعی (فقط مدیر کل).
/// نظر در انتظار بعد از تأیید برای همه نمایان می‌شود.
/// </summary>
[Authorize(Policy = PermissionKeys.Comments)]
[RequireFeature(FeatureKeys.Comments)]
public class IndexModel(ICommentModerationService moderation) : PageModel
{
    private const int PageSize = 20;

    /// <summary>pending (پیش‌فرض)، published یا hidden.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    /// <summary>شماره‌ی صفحه. (نام «page» برای مسیر Razor Pages رزرو است.)</summary>
    [BindProperty(SupportsGet = true)]
    public int P { get; set; } = 1;

    public PagedResult<CommentAdminRow> Result { get; private set; } = new([], 1, PageSize, 0);
    public int PendingCount { get; private set; }

    /// <summary>وضعیتِ تحلیل‌شده‌ی فیلتر.</summary>
    public CommentStatus Filter { get; private set; } = CommentStatus.Pending;

    public string FilterKey => Filter.ToString().ToLowerInvariant();

    public bool CanDelete => User.IsSuperAdmin();

    [TempData]
    public string? NoticeKey { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostApproveAsync(int id, CancellationToken cancellationToken)
    {
        NoticeKey = await moderation.ApproveAsync(id, User.GetUserId() ?? 0, cancellationToken) ? "Panel.Comments.Approved" : "Panel.Error.Operation";
        return RedirectBack();
    }

    public async Task<IActionResult> OnPostHideAsync(int id, CancellationToken cancellationToken)
    {
        NoticeKey = await moderation.HideAsync(id, User.GetUserId() ?? 0, cancellationToken) ? "Panel.Comments.Hidden" : "Panel.Error.Operation";
        return RedirectBack();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        // حذف واقعی فقط مدیر کل (بخش ۲ و ۶.۷ سند)
        if (!CanDelete) return Forbid();

        NoticeKey = await moderation.DeleteAsync(id, cancellationToken) ? "Panel.Comments.Deleted" : "Panel.Error.Operation";
        return RedirectBack();
    }

    private IActionResult RedirectBack() => RedirectToPage(new { status = Status, p = P });

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Filter = Status?.ToLowerInvariant() switch
        {
            "published" => CommentStatus.Published,
            "hidden" => CommentStatus.Hidden,
            _ => CommentStatus.Pending
        };

        Result = await moderation.GetCommentsAsync(Filter, P, PageSize, cancellationToken);
        PendingCount = await moderation.CountPendingAsync(cancellationToken);
    }
}
