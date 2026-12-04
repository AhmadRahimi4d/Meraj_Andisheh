using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.AgeGate;
using MerajAndisheh.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Pages.Download;

/// <summary>
/// /download/{token} — دانلود فایل با لینک موقت (مرحله‌ی ۱۴). فقط کاربر واردشده؛ توکن باید برای همین کاربر و همین فایل
/// و کمتر از ۵ دقیقه قدیمی باشد. فایل با پشتیبانی Range (ادامه‌ی دانلود) و Content-Disposition: attachment داده می‌شود.
/// هر دانلود موفق (شروع از بایت صفر) دقیقاً یک DownloadEvent می‌سازد.
/// </summary>
[Authorize]
public class IndexModel(
    IDownloadTokenService tokens,
    IDownloadService downloads,
    IFileStorage storage,
    IAgeContextAccessor ageContexts) : PageModel
{
    /// <summary>کلید resx پیام خطا (فقط وقتی صفحه‌ی خطا نمایش داده می‌شود).</summary>
    public string? ErrorKey { get; private set; }

    public async Task<IActionResult> OnGetAsync(string token, CancellationToken cancellationToken)
    {
        // لینک شامل شناسه‌ی کاربر است؛ نباید با Referer به جایی درز کند
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.Append("Referrer-Policy", "no-referrer");

        var userId = User.GetUserId();
        var check = tokens.Validate(token, userId);

        switch (check.Status)
        {
            case DownloadTokenStatus.Invalid:
                return NotFound();

            case DownloadTokenStatus.Expired:
                Response.StatusCode = StatusCodes.Status410Gone;
                ErrorKey = "Download.Error.Expired";
                return Page();

            case DownloadTokenStatus.WrongUser:
                Response.StatusCode = StatusCodes.Status403Forbidden;
                ErrorKey = "Download.Error.WrongUser";
                return Page();
        }

        var age = await ageContexts.GetAsync(HttpContext);
        var ageGroup = age.Current ?? AgeGroupDefaults.Neutral;

        var file = await downloads.ResolveAsync(check.FileId, ageGroup, cancellationToken);
        if (file is null) return NotFound();

        Stream stream;
        try
        {
            stream = await storage.OpenReadAsync(file.StorageKey, cancellationToken);
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }

        // ادامه‌ی دانلود قطع‌شده (Range از وسط فایل) دانلود تازه نیست
        if (DownloadCountingRules.IsStartOfDownload(Request.Headers.Range.ToString()))
        {
            await downloads.RecordAsync(userId!.Value, file, age.Current?.Id, cancellationToken);
        }

        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";

        // Range (ادامه‌ی دانلود) و Content-Disposition: attachment با نام اصلی فایل
        return new FileStreamResult(stream, file.MimeType)
        {
            FileDownloadName = file.FileName,
            EnableRangeProcessing = true
        };
    }
}
