namespace MerajAndisheh.Core.Services;

/// <summary>سقف‌های بانک محتوا و جستجو (بخش‌های ۳.۷، ۳.۸ و ۴).</summary>
public static class ContentSearchLimits
{
    /// <summary>تعداد کارت در هر صفحه (بخش ۴).</summary>
    public const int PageSize = 12;

    public const int MaxQueryLength = 100;
    public const int MaxWords = 8;
    public const int MaxWordLength = 50;
    public const int MaxIdsPerFilter = 50;
    public const int MaxPage = 10000;
}
