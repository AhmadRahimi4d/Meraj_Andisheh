using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.Modules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Comments;

/// <summary>
/// فهرست کلمات ممنوع (کلید comments.moderate، پشت ماژول Comments). کلمه با نرمال‌سازی فارسی ذخیره می‌شود؛
/// نظر حاوی آن، حتی از بزرگسال، وارد صف تأیید می‌شود.
/// </summary>
[Authorize(Policy = PermissionKeys.Comments)]
[RequireFeature(FeatureKeys.Comments)]
public class WordsModel(ICommentModerationService moderation) : PageModel
{
    [BindProperty]
    public string? Word { get; set; }

    public IReadOnlyList<BlockedWordRow> Words { get; private set; } = [];

    public int MaxLength => CommentRules.BlockedWordMaxLength;

    [TempData]
    public string? NoticeKey { get; set; }

    [TempData]
    public string? ErrorKey { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
        => Words = await moderation.GetBlockedWordsAsync(cancellationToken);

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        if (await moderation.AddBlockedWordAsync(Word, cancellationToken))
            NoticeKey = "Panel.Comments.Words.Added";
        else
            ErrorKey = "Panel.Comments.Words.Invalid";

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveAsync(int id, CancellationToken cancellationToken)
    {
        NoticeKey = await moderation.RemoveBlockedWordAsync(id, cancellationToken) ? "Panel.Comments.Words.Removed" : "Panel.Error.Operation";
        return RedirectToPage();
    }
}
