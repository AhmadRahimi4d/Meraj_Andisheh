using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Infrastructure.Data.Seed;

/// <summary>خود داده‌های اولیه (جدا از منطق اجرای Seed تا ویرایش داده‌ها ساده باشد).</summary>
public static class SeedData
{
    public sealed record AgeGroupSeed(string Key, string Name, int MinAge, int? MaxAge, string ThemeKey, int SortOrder);

    public sealed record TopicSeed(string Name, string[] Children);

    public sealed record ShelfSeed(string Title, HomeShelfType Type, bool IsVisible);

    public sealed record StaticPageSeed(string Slug, string Title, string Body, bool ShowInFooter);

    /// <summary>چهار رده‌ی سنی (بخش ۳.۱).</summary>
    public static IReadOnlyList<AgeGroupSeed> AgeGroups { get; } =
    [
        new("child", "کودک", 7, 11, ThemeCatalog.Playful, 1),
        new("teen", "نوجوان", 12, 15, ThemeCatalog.Modern, 2),
        new("youth", "جوان", 16, 20, ThemeCatalog.Modern, 3),
        new("adult", "بزرگسال", 21, null, ThemeCatalog.Editorial, 4)
    ];

    /// <summary>سه سطح اثرگذاری (قابل ویرایش در پنل).</summary>
    public static IReadOnlyList<string> ImpactLevels { get; } = ["کم", "متوسط", "زیاد"];

    /// <summary>موضوعات نمونه، درخت دو‌سطحی (۱۰ مورد).</summary>
    public static IReadOnlyList<TopicSeed> Topics { get; } =
    [
        new("تاریخ", ["ایران معاصر", "تاریخ جهان"]),
        new("رسانه", ["سواد رسانه‌ای", "تبلیغات"]),
        new("دشمن‌شناسی", []),
        new("اقتصاد", ["اقتصاد مقاومتی"]),
        new("فرهنگ و هنر", [])
    ];

    /// <summary>مقادیر پیش‌فرض SiteSetting (بخش ۶.۶).</summary>
    public static IReadOnlyDictionary<string, string> SiteSettings { get; } = new Dictionary<string, string>
    {
        [SiteSettingKeys.SiteTitle] = "معراج اندیشه",
        [SiteSettingKeys.SiteSubtitle] = "تبیین مستند و منبع‌دار برای همه‌ی سنین",
        [SiteSettingKeys.PersonalizationDefaultEnabled] = "1",
        [SiteSettingKeys.PersonalizationMinViews] = "3",
        [SiteSettingKeys.CommentsMaxLength] = "1000",
        [SiteSettingKeys.UploadMaxVideoMb] = "500",
        [SiteSettingKeys.UploadMaxOtherMb] = "100",
        [SiteSettingKeys.HomeItemsPerShelf] = "12"
    };

    /// <summary>
    /// قفسه‌های اولیه‌ی صفحه‌ی اصلی (مرحله‌ی ۱۸). «پیشنهادهای شما» پنهان است تا مرحله‌ی ۲۰ (شخصی‌سازی).
    /// </summary>
    public static IReadOnlyList<ShelfSeed> HomeShelves { get; } =
    [
        new("پیشنهادهای شما", HomeShelfType.Personalized, false),
        new("برترین‌های هفته", HomeShelfType.Trending, true),
        new("تازه‌ترین‌ها", HomeShelfType.Latest, true),
        new("ویژه", HomeShelfType.Featured, true)
    ];

    private const string TeamNote =
        "<p><strong>یادداشت برای تیم:</strong> این متن پیش‌نویس اولیه است و باید پیش از انتشار بازبینی و تکمیل شود. "
        + "این بند را بعد از بازبینی از «ظاهر و جانمایی ← صفحه‌های ثابت» حذف کنید.</p>";

    /// <summary>متن اولیه‌ی صفحه‌های ثابت (قالب کوتاه؛ متن نهایی با خود استودیو است).</summary>
    public static IReadOnlyList<StaticPageSeed> StaticPages { get; } =
    [
        new("about", "درباره‌ی ما",
            "<p>«معراج اندیشه» بانک محتوای تبیینی استودیو معراج اندیشه است. ما در موضوعات مختلف ویدیو، مستند، صوت، مقاله، "
            + "اینفوگرافیک، کتاب و بازی آموزشی منتشر می‌کنیم و کنار هر محتوا، منبع معتبر و قابل استناد می‌گذاریم.</p>"
            + "<p>محتوای سایت برای همه‌ی سنین است. با انتخاب رده‌ی سنی، سایت محتوای مناسب شما را در اولویت نشان می‌دهد.</p>"
            + TeamNote,
            true),
        new("contact", "تماس با ما",
            "<p>برای پیشنهاد، انتقاد یا گزارش مشکل می‌توانید از راه‌های زیر با استودیو در ارتباط باشید.</p>"
            + "<p>اگر محتوایی را دوست دارید که در سایت نیست، از بخش «درخواست محتوا» برای ما بنویسید.</p>"
            + "<p><strong>یادداشت برای تیم:</strong> راه‌های ارتباطی استودیو (ایمیل، شبکه‌های اجتماعی و ...) را اینجا بنویسید "
            + "و این بند را حذف کنید.</p>",
            true),
        new("terms", "قوانین و مقررات",
            "<p>استفاده از «معراج اندیشه» به معنی پذیرفتن این قوانین است:</p>"
            + "<ul>"
            + "<li>محتوای سایت برای آموزش و تبیین است. هنگام استفاده یا بازنشر، به منبع محتوا اشاره کنید.</li>"
            + "<li>دانلود فایل اصلی محتوا فقط برای کاربران ثبت‌نام‌شده ممکن است.</li>"
            + "<li>در نظرها مؤدب بنویسید. نظر شامل لینک یا کلمات نامناسب منتشر نمی‌شود و ممکن است پنهان یا حذف شود.</li>"
            + "<li>نظر کودکان پیش از نمایش توسط استودیو بررسی می‌شود.</li>"
            + "<li>استودیو می‌تواند حساب کاربری را که این قوانین را رعایت نکند غیرفعال کند.</li>"
            + "</ul>"
            + TeamNote,
            true),
        new("privacy", "حریم خصوصی",
            "<p>ما کمترین داده‌ی لازم را نگه می‌داریم:</p>"
            + "<ul>"
            + "<li>نام نمایشی (لقب، نه نام واقعی)، ایمیل یا شماره‌ی موبایل، و رده‌ی سنی. تاریخ تولد ذخیره نمی‌شود.</li>"
            + "<li>لایک‌ها، علاقه‌مندی‌ها و درخواست‌های محتوای شما.</li>"
            + "<li>بازدیدها و دانلودها، برای آمار سایت و پیشنهاد محتوای مرتبط. پیشنهاد محتوا را می‌توانید از هدر یا پروفایل خاموش و سابقه‌اش را پاک کنید.</li>"
            + "<li>چند کوکی ساده برای یادآوری رده‌ی سنی، شناسایی بازدیدکننده‌ی ورودنکرده و پیشنهادها.</li>"
            + "</ul>"
            + "<p>هیچ فایل یا اسکریپتی از سرویس‌های بیرونی بارگذاری نمی‌شود. حساب خود را هر زمان از صفحه‌ی پروفایل می‌توانید حذف کنید.</p>"
            + "<p><strong>یادداشت برای تیم:</strong> چون سایت کاربر کودک دارد، این متن پیش از انتشار باید توسط فرد آگاه حقوقی "
            + "بازبینی و تکمیل شود. این بند را بعد از بازبینی حذف کنید.</p>",
            true)
    ];
}
