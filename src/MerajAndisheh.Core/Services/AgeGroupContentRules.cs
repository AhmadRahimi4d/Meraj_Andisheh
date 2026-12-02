namespace MerajAndisheh.Core.Services;

/// <summary>
/// اثر رده‌ی سنی بر محتوا (بخش ۳.۲). منطق خالص؛ همتای EF آن در Infrastructure/Content/ContentAgeGroupQueryExtensions است
/// و تست‌ها هر دو را با مثال A/B/C مقایسه می‌کنند.
/// «رده‌ی هدف» خالی یعنی «همه‌ی رده‌ها».
/// </summary>
public static class AgeGroupContentRules
{
    public const int PriorityExplicit = 0;
    public const int PriorityAllGroups = 1;
    public const int PriorityOther = 2;

    /// <summary>کودک: فقط محتوایی که رده‌ی کودک را هدف دارد یا همه‌ی رده‌ها را. بقیه‌ی رده‌ها: همه چیز دیده می‌شود.</summary>
    public static bool IsVisible(AgeGroupOption group, IReadOnlyCollection<int> targetAgeGroupIds)
    {
        if (!group.IsChild) return true;
        return targetAgeGroupIds.Count == 0 || targetAgeGroupIds.Contains(group.Id);
    }

    /// <summary>گروه ترتیب برای نوجوان، جوان و بزرگسال: ۰ هدف صریح، ۱ بدون هدف (همه‌ی رده‌ها)، ۲ بقیه.</summary>
    public static int Priority(AgeGroupOption group, IReadOnlyCollection<int> targetAgeGroupIds)
    {
        if (targetAgeGroupIds.Contains(group.Id)) return PriorityExplicit;
        if (targetAgeGroupIds.Count == 0) return PriorityAllGroups;
        return PriorityOther;
    }

    /// <summary>
    /// فهرست را برای رده‌ی داده‌شده فیلتر و مرتب می‌کند. کودک: فیلتر سخت و جدیدترین اول.
    /// بقیه: سه گروه (صریح، بدون هدف، بقیه) و درون هر گروه جدیدترین اول. تاریخ خالی آخر می‌آید.
    /// </summary>
    public static IReadOnlyList<T> Arrange<T>(
        IEnumerable<T> items,
        AgeGroupOption group,
        Func<T, IReadOnlyCollection<int>> targetAgeGroupIds,
        Func<T, DateTime?> publishedAt)
    {
        var visible = items.Where(i => IsVisible(group, targetAgeGroupIds(i)));

        IOrderedEnumerable<T> ordered = group.IsChild
            ? visible.OrderByDescending(i => publishedAt(i) ?? DateTime.MinValue)
            : visible.OrderBy(i => Priority(group, targetAgeGroupIds(i)))
                     .ThenByDescending(i => publishedAt(i) ?? DateTime.MinValue);

        return ordered.ToList();
    }
}
