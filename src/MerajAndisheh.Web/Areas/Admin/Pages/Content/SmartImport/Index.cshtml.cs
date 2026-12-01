using System.Security.Cryptography;
using System.Text;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.SmartImport;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Content.SmartImport;

/// <summary>
/// ورود هوشمند محتوا (کلید content.manage؛ مرحله‌ی ۱۰): متن آماده (Prompt) با نام‌های فعلی سایت، کادر چسباندن خروجی هوش مصنوعی،
/// پیش‌نمایش (خوانده‌شده‌ها، تطبیق با سایت، «پیشنهاد ساخت») و ساخت پیش‌نویس. سایت هیچ هوش مصنوعی‌ای را صدا نمی‌زند.
/// ساختن موضوع، برچسب و شخصیتِ تازه فقط با دسترسی طبقه‌بندی (taxonomy.manage) ممکن است.
/// </summary>
[Authorize(Policy = PermissionKeys.Content)]
public class IndexModel(
    SmartImportService smartImport,
    IAuthorizationService authorization,
    IStringLocalizer<SharedResource> L) : PageModel
{
    [BindProperty]
    public SmartImportForm Form { get; set; } = new();

    /// <summary>متن آماده برای کپی (با نام‌های فعلی سایت).</summary>
    public string PromptText { get; private set; } = string.Empty;

    public SmartImportPreview? Preview { get; private set; }

    public IReadOnlyList<SmartImportIssue> Errors { get; private set; } = [];

    /// <summary>آیا این کاربر می‌تواند موضوع، برچسب یا شخصیتِ تازه بسازد؟</summary>
    public bool CanCreateTaxonomy { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadCommonAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostPreviewAsync(CancellationToken cancellationToken)
    {
        await LoadCommonAsync(cancellationToken);

        var parsed = SmartImportParser.Parse(Form.RawText);
        if (!parsed.Succeeded)
        {
            Errors = parsed.Errors;
            return Page();
        }

        Preview = await smartImport.AnalyzeAsync(parsed.Data!, cancellationToken);
        Form.PreviewHash = HashOf(Form.RawText);

        // هشدارهای خواندن (ناشناخته‌ها و ...) کنار هشدارهای تطبیق نشان داده می‌شود
        Preview = Preview with { Warnings = parsed.Warnings.Concat(Preview.Warnings).ToList() };

        // تیک‌های قبلی با پیش‌نمایش تازه معنی ندارد
        ModelState.Remove("Form.CreateTopics");
        ModelState.Remove("Form.CreateTags");
        ModelState.Remove("Form.CreatePeople");
        Form.CreateTopics = [];
        Form.CreateTags = [];
        Form.CreatePeople = [];
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        await LoadCommonAsync(cancellationToken);

        var parsed = SmartImportParser.Parse(Form.RawText);
        if (!parsed.Succeeded)
        {
            Errors = parsed.Errors;
            return Page();
        }

        // شماره‌ی تیک‌ها مال پیش‌نمایشِ قبلی است؛ اگر متن عوض شده باشد، باید دوباره پیش‌نمایش گرفت
        if (!string.Equals(Form.PreviewHash, HashOf(Form.RawText), StringComparison.Ordinal))
        {
            ModelState.AddModelError(string.Empty, L["Panel.SmartImport.TextChanged"].Value);
            return Page();
        }

        var choices = new SmartImportChoices(Form.CreateTopics.Distinct().ToList(), Form.CreateTags.Distinct().ToList(), Form.CreatePeople.Distinct().ToList());
        var result = await smartImport.CreateDraftAsync(parsed.Data!, choices, CanCreateTaxonomy, User.GetUserId() ?? 0, cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, ContentErrorMessages.For(L, result.Save));
            Preview = await smartImport.AnalyzeAsync(parsed.Data!, cancellationToken);
            return Page();
        }

        TempData["NoticeKey"] = "Panel.SmartImport.Created";
        return Redirect("/admin/content/edit/" + result.Save.Id);
    }

    private async Task LoadCommonAsync(CancellationToken cancellationToken)
    {
        CanCreateTaxonomy = (await authorization.AuthorizeAsync(User, PermissionKeys.Taxonomy)).Succeeded;

        var data = await smartImport.GetPromptDataAsync(cancellationToken);
        string List(IReadOnlyList<string> items)
            => items.Count == 0 ? L["Panel.SmartImport.PromptNone"].Value : string.Join("\n", items.Select(i => "- " + i));

        PromptText = L["Panel.SmartImport.PromptTemplate",
            List(data.TopicPaths), List(data.Tags), List(data.People),
            string.Join("، ", data.AgeGroups), string.Join("، ", data.ImpactLevels)].Value;
    }

    private static string HashOf(string? text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text ?? string.Empty)));
}
