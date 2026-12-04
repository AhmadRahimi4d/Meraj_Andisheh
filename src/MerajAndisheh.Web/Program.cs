using MerajAndisheh.Infrastructure;
using MerajAndisheh.Infrastructure.Administration;
using MerajAndisheh.Infrastructure.Authorization;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Identity;
using MerajAndisheh.Infrastructure.Otp;
using MerajAndisheh.Infrastructure.Storage;
using MerajAndisheh.Web.AgeGate;
using MerajAndisheh.Web.Downloads;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Suggest;
using MerajAndisheh.Web.Media;
using MerajAndisheh.Web.RateLimiting;
using MerajAndisheh.Web.Theming;
using Microsoft.AspNetCore.Builder;
using Serilog;

// لاگر اولیه: اگر برنامه پیش از خواندن تنظیمات خراب شود، خطا دیده شود.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // لاگ اصلی: تنظیمات از بخش "Serilog" در appsettings خوانده می‌شود.
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.AddRazorPages();

    // مرحله‌ی ۲: متن‌های رابط از فایل منابع (Resources/SharedResource.resx)
    builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

    // مرحله‌ی ۲: تعیین تم صفحه (مرحله‌ی ۱۱ بر پایه‌ی رده‌ی سنی می‌شود)
    // مرحله‌ی ۱۱: تم به رده‌ی سنی وابسته است (دیتابیس/کوکی) پس Scoped شد
    // builder.Services.AddSingleton<IThemeResolver, ThemeResolver>();
    builder.Services.AddScoped<IAgeContextAccessor, AgeContextAccessor>();
    builder.Services.AddScoped<IThemeResolver, ThemeResolver>();

    var connectionString = builder.Configuration.GetConnectionString("Default");
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("ConnectionStrings:Default is not set.");
    builder.Services.AddInfrastructure(connectionString);

    // مرحله‌ی ۷: ذخیره‌سازی فایل روی دیسک (Storage:RootPath باید مسیر مطلق و خارج از پوشه‌ی پروژه باشد)
    builder.Services.AddFileStorage(builder.Configuration);

    // مرحله‌ی ۴: حساب کاربری (Identity)، کوکی ورود و ایمیل‌های حساب
    builder.Services.AddAppIdentity();
    builder.Services.AddAppAuthentication(builder.Environment);
    builder.Services.AddScoped<AccountEmailComposer>();

    // مرحله‌ی ۶: Policy های دسترسی بخش‌به‌بخش (برای هر کلید یک Policy) و سرویس‌های پنل مدیریت
    builder.Services.AddAppAuthorization();
    builder.Services.AddAdministration();

    // مرحله‌ی ۵: کلید هش کد پیامکی (Otp:HashKey از User Secrets / تنظیمات سرور)، برگه‌ی تأیید شماره و محدودیت نرخ
    builder.Services.Configure<OtpOptions>(builder.Configuration.GetSection(OtpOptions.SectionName));
    builder.Services.AddSingleton<OtpVerificationTicket>();
    builder.Services.AddAppRateLimiting();

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error");
        app.UseHsts();
    }

    app.UseHttpsRedirection();

    // مرحله‌ی ۲: فرهنگ پیش‌فرض فارسی. زبان دوم در مرحله‌ی ۳۰ به این فهرست اضافه می‌شود.
    var supportedCultures = new[] { "fa" };
    app.UseRequestLocalization(new RequestLocalizationOptions()
        .SetDefaultCulture("fa")
        .AddSupportedCultures(supportedCultures)
        .AddSupportedUICultures(supportedCultures));

    app.UseRouting();

    // مرحله‌ی ۵: محدودیت نرخ (برای سیاست‌های نام‌دار، پس از UseRouting)
    app.UseRateLimiter();

    // مرحله‌ی ۴: شناسایی کاربر؛ مرحله‌ی ۵: پنهان‌کردن /admin از غیرهمکاران (۴۰۴)؛
    // سپس اجبار تغییر رمز موقت؛ سپس مجوزها
    app.UseAuthentication();
    app.UseAdminHidden();
    app.UseMustChangePassword();
    app.UseAuthorization();

    app.MapStaticAssets();

    // مرحله‌ی ۷: نشانی عمومی تصاویر (/media)؛ فایل‌های خصوصی از این مسیر داده نمی‌شوند
    app.MapMediaEndpoints();

    // مرحله‌ی ۱۲: پیشنهاد زنده‌ی جستجو (/api/suggest)
    app.MapSuggestEndpoints();

    // مرحله‌ی ۱۳: پخش فایل خصوصی برای پخش‌کننده‌ی درون‌سایتی (/stream/{fileId})
    app.MapStreamEndpoints();

    // مرحله‌ی ۱۴: شروع دانلود و ساخت لینک امضاشده (/download/start/{fileId})
    app.MapDownloadEndpoints();

    app.MapRazorPages().WithStaticAssets();

    // فقط در توسعه: ساخت دیتابیس / اجرای Migrationها / داده‌ی اولیه / نقش‌ها و مدیر کل اولیه.
    // (در تولید، به‌روزرسانی دیتابیس دستی و کنترل‌شده است؛ مرحله‌ی ۲۲)
    if (app.Environment.IsDevelopment())
    {
        await DatabaseInitializer.InitializeAsync(app.Services, app.Configuration);
    }

    Log.Information("برنامه‌ی معراج اندیشه شروع شد (محیط: {Environment})", app.Environment.EnvironmentName);

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "برنامه به‌دلیل خطا متوقف شد");
}
finally
{
    Log.CloseAndFlush();
}
