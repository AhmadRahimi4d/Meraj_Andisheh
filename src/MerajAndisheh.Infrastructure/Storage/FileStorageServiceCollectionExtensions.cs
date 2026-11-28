using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MerajAndisheh.Infrastructure.Storage;

public static class FileStorageServiceCollectionExtensions
{
    /// <summary>
    /// ثبت ذخیره‌سازی فایل (مرحله‌ی ۷). پیش‌نیاز: AddInfrastructure (برای IClock و AppDbContext).
    /// اگر Storage:RootPath مسیر مطلق نباشد، برنامه همان ابتدای اجرا با پیام روشن متوقف می‌شود.
    /// </summary>
    public static IServiceCollection AddFileStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<FileStorageOptions>()
            .Bind(configuration.GetSection(FileStorageOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.RootPath) && Path.IsPathRooted(o.RootPath),
                "Storage:RootPath must be set to an absolute path (outside the project folder).")
            .ValidateOnStart();

        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddScoped<IUploadLimitsProvider, UploadLimitsProvider>();
        services.AddScoped<FileUploadService>();

        return services;
    }
}
