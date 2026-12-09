using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>داده‌ی صفحه‌ی اصلی (مرحله‌ی ۱۸): اسلایدهای مجاز برای رده‌ی سنی و قفسه‌های دارای محتوا.</summary>
public interface IHomePageService
{
    /// <summary>
    /// فقط اسلاید فعال مجاز برای رده‌ی سنی، و قفسه‌ی نمایان که حداقل یک محتوای منتشرشده‌ی مجاز دارد.
    /// قواعد رده‌ی سنی (۳.۲) در همه‌ی قفسه‌ها اعمال می‌شود.
    /// </summary>
    Task<HomePageView> GetAsync(AgeGroupOption ageGroup, TopicTree topics, CancellationToken cancellationToken = default);
}
