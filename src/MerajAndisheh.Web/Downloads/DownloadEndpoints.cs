using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.AgeGate;
using MerajAndisheh.Web.Identity;

namespace MerajAndisheh.Web.Downloads;

/// <summary>
/// شروع دانلود: /download/start/{fileId} (مرحله‌ی ۱۴). فقط برای فایل قابل‌دانلودِ محتوای منتشرشده‌ی مجاز برای رده‌ی سنی.
/// کاربر ثبت‌نام‌شده ← لینک امضاشده‌ی ۵ دقیقه‌ای /download/{token}؛ ورودنکرده ← صفحه‌ی ورود و بازگشت به همان محتوا.
/// خود دانلود (و ثبت DownloadEvent) در صفحه‌ی /download/{token} انجام می‌شود، نه اینجا.
/// </summary>
public static class DownloadEndpoints
{
    public static IEndpointRouteBuilder MapDownloadEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/download/start/{fileId:int}", async (
            int fileId,
            HttpContext context,
            IAgeContextAccessor ageContexts,
            IDownloadService downloads,
            IDownloadTokenService tokens,
            CancellationToken cancellationToken) =>
        {
            var age = await ageContexts.GetAsync(context);
            var ageGroup = age.Current ?? AgeGroupDefaults.Neutral;

            var file = await downloads.ResolveAsync(fileId, ageGroup, cancellationToken);
            if (file is null) return Results.NotFound();

            // نباید در کش مرورگر بماند
            context.Response.Headers.CacheControl = "no-store";

            var userId = context.User.GetUserId();
            if (userId is null)
            {
                var back = "/content/" + Uri.EscapeDataString(file.ContentSlug);
                return Results.Redirect("/account/login?returnUrl=" + Uri.EscapeDataString(back));
            }

            var token = tokens.Create(userId.Value, file.FileId);
            return Results.Redirect("/download/" + Uri.EscapeDataString(token));
        });

        return app;
    }
}
