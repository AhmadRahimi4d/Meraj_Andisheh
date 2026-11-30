using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MerajAndisheh.Infrastructure.Content;

public static class ContentServiceCollectionExtensions
{
    /// <summary>
    /// ثبت سرویس‌های مدیریت محتوا (مرحله‌ی ۹). ContentAdminService به FileUploadService و IFileStorage
    /// (AddFileStorage مرحله‌ی ۷) نیاز دارد.
    /// </summary>
    public static IServiceCollection AddContentAdministration(this IServiceCollection services)
    {
        services.AddSingleton<ContentPublishValidator>();
        services.AddSingleton<IContentHtmlSanitizer, GanssContentHtmlSanitizer>();
        services.AddScoped<ContentAdminService>();
        services.AddScoped<ContentOptionsService>();
        return services;
    }
}
