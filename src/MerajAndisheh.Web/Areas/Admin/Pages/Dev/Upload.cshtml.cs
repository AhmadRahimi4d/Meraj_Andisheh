using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Media;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Dev;

/// <summary>
/// ابزار آزمایشی آپلود (مرحله‌ی ۷): فقط برای تست معیارهای ذخیره‌سازی؛ فقط مدیر کل و فقط در حالت توسعه
/// (در تولید ۴۰۴ می‌دهد). فرم محتوا در مرحله‌ی ۹ همین FileUploadService را به کار می‌گیرد.
/// </summary>
[Authorize(Policy = PolicyNames.SuperAdminOnly)]
[RequestSizeLimit(UploadHttpLimits.MaxRequestBytes)]
[RequestFormLimits(MultipartBodyLengthLimit = UploadHttpLimits.MaxRequestBytes)]
public class UploadModel(
    FileUploadService uploads,
    IFileStorage storage,
    IUploadLimitsProvider limitsProvider,
    IWebHostEnvironment environment,
    ILogger<UploadModel> logger) : PageModel
{
    [BindProperty]
    public IFormFile? Upload { get; set; }

    [BindProperty]
    public StorageArea Area { get; set; } = StorageArea.Private;

    public UploadLimits Limits { get; private set; } = UploadLimits.Default;

    /// <summary>فایل ذخیره‌شده‌ی همین درخواست.</summary>
    public StoredFile? Stored { get; private set; }

    /// <summary>نشانی عمومی فایل ذخیره‌شده (فقط برای تصویر عمومی).</summary>
    public string? PublicUrl { get; private set; }

    /// <summary>کلید resx خطا و آرگومان اختیاری آن (مثلاً سقف مگابایت).</summary>
    public string? ErrorKey { get; private set; }

    public int? ErrorArgument { get; private set; }

    [TempData]
    public string? NoticeKey { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment()) return NotFound();

        Limits = await limitsProvider.GetAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment()) return NotFound();

        Limits = await limitsProvider.GetAsync(cancellationToken);

        if (Upload is null || Upload.Length == 0)
        {
            ErrorKey = Upload is null ? "Panel.Upload.Error.NoFile" : "Panel.Upload.Error.EmptyFile";
            return Page();
        }

        await using var stream = Upload.OpenReadStream();
        var result = await uploads.UploadAsync(stream, Upload.FileName, Area, cancellationToken);

        if (!result.Succeeded)
        {
            ErrorKey = "Panel.Upload.Error." + result.Error;
            ErrorArgument = result.LimitMb;
            logger.LogWarning("Upload rejected for user {UserId}: {Error} ({FileName}, {Length} bytes)",
                User.GetUserId(), result.Error, Upload.FileName, Upload.Length);
            return Page();
        }

        Stored = result.File;
        PublicUrl = StorageKeyRules.PublicUrlFor(Stored!.Key);
        logger.LogInformation("File stored by user {UserId}: {Key} ({Category}, {Size} bytes)",
            User.GetUserId(), Stored.Key, Stored.Category, Stored.SizeBytes);

        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(string? key, CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment()) return NotFound();

        if (!StorageKeyRules.IsValid(key))
        {
            NoticeKey = "Panel.Upload.Error.InvalidKey";
            return RedirectToPage();
        }

        await storage.DeleteAsync(key!, cancellationToken);
        logger.LogInformation("Stored file deleted by user {UserId}: {Key}", User.GetUserId(), key);

        NoticeKey = "Panel.Upload.Deleted";
        return RedirectToPage();
    }
}
