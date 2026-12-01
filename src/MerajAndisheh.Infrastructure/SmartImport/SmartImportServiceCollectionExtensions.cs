using Microsoft.Extensions.DependencyInjection;

namespace MerajAndisheh.Infrastructure.SmartImport;

public static class SmartImportServiceCollectionExtensions
{
    /// <summary>ثبت سرویس ورود هوشمند (مرحله‌ی ۱۰). به سرویس‌های محتوا و طبقه‌بندی (مراحل ۸ و ۹) نیاز دارد.</summary>
    public static IServiceCollection AddSmartImport(this IServiceCollection services)
    {
        services.AddScoped<SmartImportService>();
        return services;
    }
}
