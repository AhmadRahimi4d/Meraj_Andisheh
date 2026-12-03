namespace MerajAndisheh.Core.Services;

/// <summary>
/// قاعده‌ی شمارش بازدید (بخش ۳.۹): یک بازدید به ازای هر بازدیدکننده، هر محتوا، هر ۳۰ دقیقه.
/// پنجره از آخرین بازدیدِ «شمرده‌شده» شروع می‌شود، نه از آخرین بازدید.
/// مثال سند: بازدید در ۱۰:۰۰ و ۱۰:۱۵ و ۱۰:۴۰ ← ۲ بازدید شمرده می‌شود (۱۰:۰۰ و ۱۰:۴۰).
/// دقیقاً ۳۰ دقیقه بعد از آخرین بازدید شمرده‌شده، بازدید تازه شمرده می‌شود.
/// </summary>
public static class ViewCountingRules
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(30);

    /// <summary>
    /// آیا بازدیدِ الان باید شمرده شود؟
    /// lastCountedAt = زمان آخرین بازدید شمرده‌شده‌ی همین بازدیدکننده برای همین محتوا (یا null اگر نداشته).
    /// </summary>
    public static bool ShouldCount(DateTime? lastCountedAt, DateTime now)
        => lastCountedAt is null || now - lastCountedAt.Value >= Window;
}
