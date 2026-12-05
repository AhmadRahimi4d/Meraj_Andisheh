using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Modules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Comments;

/// <summary>گزارش‌های نظرها (کلید comments.moderate، پشت ماژول Comments): پنهان‌کردن نظر یا بستن گزارش.</summary>
[Authorize(Policy = PermissionKeys.Comments)]
[RequireFeature(FeatureKeys.Comments)]
public class ReportsModel(ICommentModerationService moderation) : PageModel
{
    private const int PageSize = 20;

    [BindProperty(SupportsGet = true)]
    public int P { get; set; } = 1;

    public PagedResult<CommentReportRow> Result { get; private set; } = new([], 1, PageSize, 0);

    [TempData]
    public string? NoticeKey { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
        => Result = await moderation.GetReportsAsync(P, PageSize, cancellationToken);

    /// <summary>نظر پنهان می‌شود و گزارش‌هایش بسته می‌شود.</summary>
    public async Task<IActionResult> OnPostHideAsync(int commentId, CancellationToken cancellationToken)
    {
        var hidden = await moderation.HideAsync(commentId, User.GetUserId() ?? 0, cancellationToken);
        if (hidden) await moderation.DismissReportsAsync(commentId, cancellationToken);

        NoticeKey = hidden ? "Panel.Comments.Hidden" : "Panel.Error.Operation";
        return RedirectToPage(new { p = P });
    }

    /// <summary>نظر بی‌اشکال است؛ فقط گزارش‌ها بسته می‌شود.</summary>
    public async Task<IActionResult> OnPostDismissAsync(int commentId, CancellationToken cancellationToken)
    {
        await moderation.DismissReportsAsync(commentId, cancellationToken);

        NoticeKey = "Panel.Comments.ReportsDismissed";
        return RedirectToPage(new { p = P });
    }
}
