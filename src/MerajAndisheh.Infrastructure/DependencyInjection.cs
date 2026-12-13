using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Infrastructure.AgeGroups;
using MerajAndisheh.Infrastructure.Administration;
using MerajAndisheh.Infrastructure.Comments;
using MerajAndisheh.Infrastructure.Dashboard;
using MerajAndisheh.Infrastructure.ContentRequests;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Downloads;
using MerajAndisheh.Infrastructure.Home;
using MerajAndisheh.Infrastructure.StaticPages;
using MerajAndisheh.Infrastructure.Identity;
using MerajAndisheh.Infrastructure.Reactions;
using MerajAndisheh.Infrastructure.Taxonomy;
using MerajAndisheh.Infrastructure.Messaging;
using MerajAndisheh.Infrastructure.Otp;
using MerajAndisheh.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MerajAndisheh.Infrastructure;

/// <summary>ثبت سرویس‌های لایه‌ی Infrastructure (مثل ماژول Hilt در اندروید).</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string is empty.", nameof(connectionString));

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
        services.AddSingleton<IClock, SystemClock>();

        // مرحله‌ی ۱۱: فهرست رده‌های سنی فعال (کوتاه‌مدت در حافظه؛ با ویرایش رده باطل می‌شود)
        services.AddSingleton<IAgeGroupCatalog, AgeGroupCatalog>();

        // مرحله‌ی ۱۲: درخت موضوعات فعال (کوتاه‌مدت در حافظه؛ با ویرایش موضوع باطل می‌شود) و جستجوی بانک محتوا
        services.AddSingleton<ITopicCatalog, TopicCatalog>();
        services.AddScoped<IContentSearchService, ContentSearchService>();

        // مرحله‌ی ۱۳: صفحه‌ی جزئیات محتوا (فایل‌های قابل پخش، محتوای مرتبط) و ثبت بازدید با قاعده‌ی ۳۰ دقیقه
        services.AddScoped<IContentDetailService, ContentDetailService>();
        services.AddScoped<IViewTracker, ViewTracker>();

        // مرحله‌ی ۱۴: دانلود محدود به کاربر ثبت‌نام‌شده با لینک امضاشده‌ی ۵ دقیقه‌ای
        services.AddScoped<IDownloadService, DownloadService>();
        services.AddScoped<IDownloadTokenService, DownloadTokenService>();

        // مرحله‌ی ۱۵: لایک، علاقه‌مندی، تاریخچه‌ی دانلود و حذف حساب
        services.AddScoped<IContentReactionService, ContentReactionService>();
        services.AddScoped<IDownloadHistoryService, DownloadHistoryService>();
        services.AddScoped<IAccountDeletionService, AccountDeletionService>();

        // مرحله‌ی ۱۶: نظرات و نظارت، و اجبار روشن/خاموش بودن ماژول‌ها
        services.AddScoped<IFeatureGate, FeatureGate>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ICommentModerationService, CommentModerationService>();

        // مرحله‌ی ۱۷: درخواست محتوا (پشت ماژول ContentRequests) و مدیریت آن در پنل
        services.AddScoped<IContentRequestService, ContentRequestService>();
        services.AddScoped<IContentRequestAdminService, ContentRequestAdminService>();

        // مرحله‌ی ۱۸: صفحه‌ی اصلی (اسلایدر و قفسه‌ها)، صفحه‌های ثابت و مدیریت آن‌ها در پنل
        services.AddScoped<IHomePageService, HomePageService>();
        services.AddScoped<IStaticPageService, StaticPageService>();
        services.AddScoped<HeroSlideAdminService>();
        services.AddScoped<HomeShelfAdminService>();
        services.AddScoped<StaticPageAdminService>();

        // مرحله‌ی ۱۹: آمار پایه‌ی داشبورد
        services.AddScoped<IDashboardService, DashboardService>();

        // مرحله‌ی ۴: نسخه‌ی Dev ایمیل (نوشتن در لاگ). مرحله‌ی ۲۲ با SMTP جایگزین می‌شود.
        services.AddSingleton<IEmailSender, LogEmailSender>();

        // مرحله‌ی ۵: نسخه‌ی Dev پیامک (نوشتن در لاگ). ارائه‌دهنده‌ی واقعی پیش از مرحله‌ی ۲۲ جایگزین می‌شود.
        services.AddSingleton<ISmsSender, LogSmsSender>();

        // مرحله‌ی ۵: کد پیامکی (OTP)
        services.AddOtp();

        return services;
    }
}
