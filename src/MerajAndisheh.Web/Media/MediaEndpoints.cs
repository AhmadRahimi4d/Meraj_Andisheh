using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Web.Media;

/// <summary>
/// نشانی عمومی تصاویر: /media/{سال}/{ماه}/{guid}.{png|jpg|jpeg|webp} (تصویر شاخص و عکس شخصیت).
/// فقط تصویرِ ذخیره‌شده در محل «عمومی» داده می‌شود؛ فایل خصوصی یا غیرتصویری از این نشانی هرگز در دسترس نیست (۴۰۴).
/// </summary>
public static class MediaEndpoints
{
    public static IEndpointRouteBuilder MapMediaEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/media/{**path}", async (string? path, IFileStorage storage, HttpContext context, CancellationToken cancellationToken) =>
        {
            if (!StorageKeyRules.TryGetPublicImageKey(path, out var key))
                return Results.NotFound();

            Stream stream;
            try
            {
                stream = await storage.OpenReadAsync(key, cancellationToken);
            }
            catch (FileNotFoundException)
            {
                return Results.NotFound();
            }

            var mimeType = FileTypeRules.MimeTypeFor(StorageKeyRules.ExtensionOf(key)!);

            // نام فایل GUID و تغییرناپذیر است؛ پس کش بلندمدت امن است
            context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            context.Response.Headers.XContentTypeOptions = "nosniff";

            return Results.File(stream, mimeType);
        });

        return app;
    }
}
