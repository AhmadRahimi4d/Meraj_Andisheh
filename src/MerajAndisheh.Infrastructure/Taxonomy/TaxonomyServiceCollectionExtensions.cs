using Microsoft.Extensions.DependencyInjection;

namespace MerajAndisheh.Infrastructure.Taxonomy;

public static class TaxonomyServiceCollectionExtensions
{
    /// <summary>
    /// ثبت سرویس‌های مدیریت طبقه‌بندی (مرحله‌ی ۸). PersonAdminService به FileUploadService و IFileStorage
    /// (AddFileStorage مرحله‌ی ۷) نیاز دارد.
    /// </summary>
    public static IServiceCollection AddTaxonomyAdministration(this IServiceCollection services)
    {
        services.AddScoped<TopicAdminService>();
        services.AddScoped<TagAdminService>();
        services.AddScoped<PersonAdminService>();
        services.AddScoped<ImpactLevelAdminService>();
        services.AddScoped<AgeGroupAdminService>();
        return services;
    }
}
