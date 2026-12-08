using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Identity;
using MerajAndisheh.Web.AgeGate;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Models.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Pages.Account;

/// <summary>
/// پروفایل کاربر (/account/profile) — مرحله‌ی ۱۵: ویرایش نام نمایشی و رده‌ی سنی، علاقه‌مندی‌ها، تاریخچه‌ی دانلودها
/// و حذف حساب (بخش ۶.۷). همه‌ی داده‌ها فقط برای خود کاربر است (از شناسه‌ی کاربرِ واردشده خوانده می‌شود، نه از ورودی).
/// </summary>
[Authorize]
public class ProfileModel(
    UserManager<AppUser> users,
    SignInManager<AppUser> signInManager,
    IAgeGroupCatalog ageGroupCatalog,
    IAgeContextAccessor ageContexts,
    IContentReactionService reactions,
    IDownloadHistoryService downloadHistory,
    IAccountDeletionService deletion,
    IContentRequestService contentRequests,
    IFeatureGate features,
    IStringLocalizer<SharedResource> L) : PageModel
{
    [BindProperty]
    public ProfileInput Input { get; set; } = new();

    [BindProperty]
    public DeleteAccountInput Delete { get; set; } = new();

    public List<SelectListItem> AgeGroups { get; private set; } = [];
    public IReadOnlyList<ContentCardRow> Favorites { get; private set; } = [];
    public IReadOnlyList<DownloadHistoryRow> Downloads { get; private set; } = [];

    /// <summary>حساب رمز دارد؟ (ثبت‌نام‌شده با موبایل رمز ندارد) ← روش تأیید حذف حساب.</summary>
    public bool HasPassword { get; private set; }

    /// <summary>حذف حساب فقط برای اعضا؛ همکار و مدیر کل نه.</summary>
    public bool CanDelete { get; private set; }

    /// <summary>ماژول درخواست محتوا روشن است؟ (مرحله‌ی ۱۷) فقط آن‌وقت بخش «درخواست‌های من» دیده می‌شود.</summary>
    public bool RequestsEnabled { get; private set; }

    /// <summary>تعداد درخواست‌های باز (ثبت‌شده یا در حال انجام) کاربر.</summary>
    public int OpenRequests { get; private set; }

    /// <summary>پیام موفقیت (کلید resx) پس از ذخیره.</summary>
    public string? SuccessKey { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        SuccessKey = TempData["ProfileSuccess"] as string;
        Input = new ProfileInput { DisplayName = user.DisplayName, AgeGroupId = user.AgeGroupId };

        await LoadAsync(user, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostDetailsAsync(CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        var groups = await ageGroupCatalog.GetActiveAsync(cancellationToken);

        var displayName = ProfileRules.NormalizeDisplayName(Input.DisplayName);
        if (displayName is null)
            ModelState.AddModelError("Input.DisplayName", L["Account.Error.DisplayNameInvalid", AccountRules.DisplayNameMaxLength]);

        var chosen = groups.FirstOrDefault(g => g.Id == Input.AgeGroupId);
        if (chosen is null)
            ModelState.AddModelError("Input.AgeGroupId", L["Account.Error.AgeGroupInvalid"]);

        if (!ModelState.IsValid)
        {
            await LoadAsync(user, cancellationToken);
            return Page();
        }

        user.DisplayName = displayName!;
        user.AgeGroupId = chosen!.Id;

        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, L["Account.Error.Unknown"]);
            await LoadAsync(user, cancellationToken);
            return Page();
        }

        // رده‌ی پروفایل غالب است؛ کوکی هم هم‌راستا می‌شود. کوکی ورود از نو ساخته می‌شود تا نام تازه در هدر بیاید
        AgeCookie.Write(Response, chosen.Key, Request.IsHttps);
        await signInManager.RefreshSignInAsync(user);

        TempData["ProfileSuccess"] = "Profile.Saved";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveBookmarkAsync(int contentId, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is int userId)
        {
            await reactions.RemoveBookmarkAsync(userId, contentId, cancellationToken);
        }

        return LocalRedirect("/account/profile#favorites");
    }

    public async Task<IActionResult> OnPostDeleteAsync(CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        if (IsStaff())
        {
            ModelState.AddModelError(string.Empty, L["Profile.Delete.NotAllowed"]);
            await LoadAsync(user, cancellationToken);
            return Page();
        }

        var accountHasPassword = await users.HasPasswordAsync(user);

        bool confirmed;
        string wrongKey;
        if (accountHasPassword)
        {
            // شمارش ورود ناموفق و قفل حساب هم اعمال می‌شود (lockoutOnFailure)
            confirmed = !string.IsNullOrEmpty(Delete.Confirmation)
                && (await signInManager.CheckPasswordSignInAsync(user, Delete.Confirmation, lockoutOnFailure: true)).Succeeded;
            wrongKey = "Profile.Delete.WrongPassword";
        }
        else
        {
            confirmed = ProfileRules.DeletionConfirmationMatches(Delete.Confirmation, user.DisplayName);
            wrongKey = "Profile.Delete.WrongName";
        }

        if (!confirmed)
        {
            ModelState.AddModelError("Delete.Confirmation", L[wrongKey]);
            await LoadAsync(user, cancellationToken);
            return Page();
        }

        var outcome = await deletion.DeleteAsync(user.Id, cancellationToken);
        if (outcome != AccountDeletionResult.Deleted)
        {
            ModelState.AddModelError(string.Empty, L[outcome == AccountDeletionResult.NotAllowed ? "Profile.Delete.NotAllowed" : "Account.Error.Unknown"]);
            await LoadAsync(user, cancellationToken);
            return Page();
        }

        await signInManager.SignOutAsync();
        return LocalRedirect("/");
    }

    private bool IsStaff() => User.IsSuperAdmin() || User.IsInRole(RoleNames.Staff);

    private async Task LoadAsync(AppUser user, CancellationToken cancellationToken)
    {
        var age = await ageContexts.GetAsync(HttpContext);
        var ageGroup = age.Current ?? AgeGroupDefaults.Neutral;

        var groups = await ageGroupCatalog.GetActiveAsync(cancellationToken);
        AgeGroups = groups.Select(g => new SelectListItem(g.Name, g.Id.ToString())).ToList();

        HasPassword = await users.HasPasswordAsync(user);
        CanDelete = !IsStaff();

        Favorites = await reactions.GetBookmarksAsync(user.Id, ageGroup, ProfileLimits.FavoritesMax, cancellationToken);
        Downloads = await downloadHistory.GetAsync(user.Id, ageGroup, ProfileLimits.DownloadHistoryMax, cancellationToken);

        RequestsEnabled = await features.IsEnabledAsync(FeatureKeys.ContentRequests, cancellationToken);
        OpenRequests = RequestsEnabled ? await contentRequests.CountOpenAsync(user.Id, cancellationToken) : 0;
    }
}
