using MerajAndisheh.Infrastructure.Data.Seed;
using MerajAndisheh.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.Data;

/// <summary>
/// اجرای Migrationها و داده‌ی اولیه هنگام شروع برنامه (فقط در حالت توسعه فراخوانی می‌شود).
/// ترتیب: Migration ← داده‌ی اولیه ← نقش‌ها ← مدیر کل اولیه (از تنظیمات مخفی) ← (اختیاری) محتوای نمونه.
/// محتوای نمونه (مرحله‌ی ۱۲): تنظیم Dev:SeedSampleContent=true ← ساخت ۱۰۰۰ محتوا؛ Dev:RemoveSampleContent=true ← پاک‌کردن همه‌ی نمونه‌ها.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();
        await DatabaseSeeder.SeedAsync(db);

        var identitySeeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
        await identitySeeder.SeedRolesAsync();
        await identitySeeder.SeedSuperAdminAsync(
            configuration["SuperAdmin:Email"],
            configuration["SuperAdmin:TemporaryPassword"]);

        await HandleSampleContentAsync(scope.ServiceProvider, db, configuration);
    }

    private static async Task HandleSampleContentAsync(IServiceProvider services, AppDbContext db, IConfiguration configuration)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("SampleContent");

        if (IsEnabled(configuration, "Dev:RemoveSampleContent"))
        {
            var removed = await SampleContentSeeder.RemoveAsync(db);
            logger.LogInformation("Sample content removed: {Count}", removed);
            return;
        }

        if (!IsEnabled(configuration, "Dev:SeedSampleContent")) return;

        // سازنده‌ی نمونه‌ها: اولین کاربر (مدیر کل اولیه)
        var creatorId = await db.Users.OrderBy(u => u.Id).Select(u => (int?)u.Id).FirstOrDefaultAsync();
        if (creatorId is null)
        {
            logger.LogWarning("Sample content skipped: no user exists yet (set SuperAdmin:Email and run again).");
            return;
        }

        var created = await SampleContentSeeder.SeedAsync(db, creatorId.Value, SampleContentSeeder.DefaultCount, DateTime.UtcNow);
        logger.LogInformation("Sample content created: {Count}", created);
    }

    // بدون وابستگی به پکیج Binder: مقدار متنی true/false تنظیمات خوانده می‌شود
    private static bool IsEnabled(IConfiguration configuration, string key)
        => bool.TryParse(configuration[key], out var value) && value;
}
