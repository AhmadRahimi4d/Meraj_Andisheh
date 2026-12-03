using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.AgeGate;

namespace MerajAndisheh.Web.Media;

/// <summary>
/// پخش فایل خصوصی: /stream/{fileId} (مرحله‌ی ۱۳). برای همه‌ی بازدیدکننده‌ها (پخش درون‌سایتی)، ولی فقط برای:
/// فایل اصلی یا پیش‌نمایشِ غیرخارجیِ محتوای «منتشرشده‌ی مجاز برای رده‌ی سنی»، و فقط ویدیو، صوت، تصویر و PDF.
/// فایل Word، پاورپوینت، zip و ... از اینجا داده نمی‌شود؛ دانلود آن‌ها مرحله‌ی ۱۴ (کاربر ثبت‌نام‌شده) است.
/// Range پشتیبانی می‌شود (پرش در ویدیو). این مسیر شمارنده‌ی دانلود را زیاد نمی‌کند و DownloadEvent نمی‌سازد.
/// </summary>
public static class StreamEndpoints
{
    public static IEndpointRouteBuilder MapStreamEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/stream/{fileId:int}", async (
            int fileId,
            HttpContext context,
            IAgeContextAccessor ageContexts,
            IContentDetailService details,
            IFileStorage storage,
            CancellationToken cancellationToken) =>
        {
            var age = await ageContexts.GetAsync(context);
            var ageGroup = age.Current ?? AgeGroupDefaults.Neutral;

            var file = await details.FindStreamableFileAsync(fileId, ageGroup, cancellationToken);
            if (file is null) return Results.NotFound();

            Stream stream;
            try
            {
                stream = await storage.OpenReadAsync(file.StorageKey, cancellationToken);
            }
            catch (FileNotFoundException)
            {
                return Results.NotFound();
            }

            // دسترسی به وضعیت محتوا بستگی دارد (ممکن است بایگانی شود)؛ پس کش مشترک نه
            context.Response.Headers.CacheControl = "private, no-cache";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";

            return Results.Stream(stream, file.MimeType, enableRangeProcessing: true);
        });

        return app;
    }
}
