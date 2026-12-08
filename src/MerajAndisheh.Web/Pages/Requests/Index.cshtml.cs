using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.AgeGate;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Models.Requests;
using MerajAndisheh.Web.Modules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Pages.Requests;

/// <summary>
/// درخواست محتوا (/requests) — مرحله‌ی ۱۷: فرم ثبت و «درخواست‌های من» با وضعیت.
/// فقط کاربر واردشده (ورودنکرده به صفحه‌ی ورود می‌رود و برمی‌گردد) و فقط وقتی ماژول ContentRequests روشن است (وگرنه ۴۰۴).
/// داده‌ها همیشه با شناسه‌ی کاربرِ واردشده خوانده می‌شود، نه از ورودی؛ پس کاربر درخواست دیگران را نمی‌بیند.
/// </summary>
[Authorize]
[RequireFeature(FeatureKeys.ContentRequests)]
public class IndexModel(IContentRequestService contentRequests, IAgeContextAccessor ageContexts) : PageModel
{
    [BindProperty]
    public ContentRequestInput Input { get; set; } = new();

    public IReadOnlyList<MyContentRequestView> Items { get; private set; } = [];

    /// <summary>تعداد درخواست‌های باز (ثبت‌شده یا در حال انجام) این کاربر.</summary>
    public int OpenCount { get; private set; }

    /// <summary>تا سقف ۳ درخواست باز می‌شود ثبت کرد.</summary>
    public bool CanSubmit => OpenCount < ContentRequestRules.MaxOpenPerUser;

    /// <summary>پیام موفقیت (کلید resx) پس از ثبت.</summary>
    [TempData]
    public string? NoticeKey { get; set; }

    /// <summary>پیام خطا (کلید resx) و عددِ جایگزین {0} آن (با ارقام فارسی)، وقتی ثبت انجام نشد.</summary>
    public string? ErrorKey { get; private set; }

    public string ErrorArg { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not int userId) return Challenge();

        await LoadAsync(userId, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not int userId) return Challenge();

        var result = await contentRequests.SubmitAsync(userId, Input.Title, Input.Description, Input.Link, cancellationToken);

        if (result.Status == ContentRequestSubmitStatus.Created)
        {
            NoticeKey = "Requests.Notice.Created";
            return RedirectToPage();
        }

        // کلید پیام = Requests.Error.{وضعیت}؛ نوشته‌های کاربر در فرم می‌ماند
        ErrorKey = "Requests.Error." + result.Status;
        ErrorArg = PersianDate.ToPersianDigits(result.Status switch
        {
            ContentRequestSubmitStatus.TitleTooLong => ContentRequestRules.TitleMaxLength.ToString(),
            ContentRequestSubmitStatus.DescriptionTooLong => ContentRequestRules.DescriptionMaxLength.ToString(),
            ContentRequestSubmitStatus.LimitReached => ContentRequestRules.MaxOpenPerUser.ToString(),
            _ => string.Empty
        });

        await LoadAsync(userId, cancellationToken);
        return Page();
    }

    private async Task LoadAsync(int userId, CancellationToken cancellationToken)
    {
        var age = await ageContexts.GetAsync(HttpContext);
        var ageGroup = age.Current ?? AgeGroupDefaults.Neutral;

        Items = await contentRequests.GetMineAsync(userId, ageGroup, cancellationToken);
        OpenCount = Items.Count(item => ContentRequestRules.IsOpen(item.Status));
    }
}
