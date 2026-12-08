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
/// جزئیات یک درخواست در پنل (کلید requests.manage، پشت ماژول ContentRequests): تغییر وضعیت، یادداشت (برای کاربر دیده می‌شود)
/// و لینک‌کردن درخواست «انجام‌شده» به یک محتوای منتشرشده.
/// </summary>
[Authorize(Policy = PermissionKeys.Requests)]
[RequireFeature(FeatureKeys.ContentRequests)]
public class DetailModel(IContentRequestAdminService requests) : PageModel
{
    private const int CandidateCount = 8;

    public ContentRequestAdminDetail Item { get; private set; } = null!;

    /// <summary>عبارت جستجوی محتوا برای لینک‌کردن.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    public IReadOnlyList<ContentLinkCandidate> Candidates { get; private set; } = [];

    [TempData]
    public string? NoticeKey { get; set; }

    [TempData]
    public string? ErrorKey { get; set; }

    /// <summary>لینک پیشنهادی کاربر فقط وقتی نشانی مطلق http یا https باشد به‌صورت لینک نمایش داده می‌شود.</summary>
    public string? SafeLink
        => Uri.TryCreate(Item.Link, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            ? uri.AbsoluteUri
            : null;

    public bool CanLink => ContentRequestRules.CanLinkContent(Item.Status);

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var item = await requests.GetAsync(id, cancellationToken);
        if (item is null) return NotFound();

        Item = item;

        if (CanLink && !string.IsNullOrWhiteSpace(Q))
        {
            Candidates = await requests.SearchPublishedContentAsync(Q, CandidateCount, cancellationToken);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(int id, string? status, string? note, CancellationToken cancellationToken)
    {
        if (!ContentRequestRules.TryParseStatus(status, out var parsed))
        {
            ErrorKey = "Panel.Error.Operation";
            return RedirectToPage(new { id });
        }

        switch (await requests.UpdateAsync(id, parsed, note, cancellationToken))
        {
            case ContentRequestUpdateResult.Updated:
                NoticeKey = "Panel.Requests.Updated";
                break;
            case ContentRequestUpdateResult.NoteTooLong:
                ErrorKey = "Panel.Requests.Error.NoteTooLong";
                break;
            default:
                return NotFound();
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostLinkAsync(int id, int contentId, CancellationToken cancellationToken)
    {
        switch (await requests.LinkContentAsync(id, contentId, cancellationToken))
        {
            case ContentRequestLinkResult.Linked:
                NoticeKey = "Panel.Requests.Linked";
                break;
            case ContentRequestLinkResult.NotDone:
                ErrorKey = "Panel.Requests.Link.NotDone";
                break;
            case ContentRequestLinkResult.ContentNotFound:
                ErrorKey = "Panel.Requests.Error.ContentNotFound";
                break;
            default:
                return NotFound();
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostUnlinkAsync(int id, CancellationToken cancellationToken)
    {
        if (!await requests.UnlinkContentAsync(id, cancellationToken)) return NotFound();

        NoticeKey = "Panel.Requests.Unlinked";
        return RedirectToPage(new { id });
    }
}
