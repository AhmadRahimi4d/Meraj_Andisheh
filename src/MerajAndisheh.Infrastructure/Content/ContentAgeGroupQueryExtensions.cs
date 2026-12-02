using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>
/// قواعد رده‌ی سنی (بخش ۳.۲) به‌صورت Query آماده‌ی EF برای همه‌ی فهرست‌های عمومی (مرحله‌ی ۱۲ به بعد).
/// همتای EF کلاس AgeGroupContentRules است؛ تست‌ها هر دو را با مثال A/B/C مقایسه می‌کنند.
/// فیلتر «منتشرشده» اینجا نیست و به عهده‌ی فراخواننده است.
/// </summary>
public static class ContentAgeGroupQueryExtensions
{
    /// <summary>کودک: فقط محتوای هدف‌دار کودک یا بدون هدف (همه‌ی رده‌ها). بقیه‌ی رده‌ها: بدون فیلتر.</summary>
    public static IQueryable<ContentItem> VisibleForAgeGroup(this IQueryable<ContentItem> query, AgeGroupOption group)
    {
        if (!group.IsChild) return query;

        var groupId = group.Id;
        return query.Where(c => !c.AgeGroups.Any() || c.AgeGroups.Any(a => a.AgeGroupId == groupId));
    }

    /// <summary>
    /// ترتیب پیش‌فرض: کودک جدیدترین اول؛ بقیه سه گروه (هدف صریح، بدون هدف، بقیه) و درون هر گروه جدیدترین اول.
    /// برای ترتیب‌های «پربازدیدترین» و «پرلایک‌ترین» (مرحله‌ی ۱۲) استفاده نمی‌شود.
    /// </summary>
    public static IOrderedQueryable<ContentItem> OrderByAgeGroupPriority(this IQueryable<ContentItem> query, AgeGroupOption group)
    {
        var groupId = group.Id;

        if (group.IsChild)
        {
            return query.OrderByDescending(c => c.PublishedAt).ThenByDescending(c => c.Id);
        }

        return query
            .OrderBy(c => c.AgeGroups.Any(a => a.AgeGroupId == groupId)
                ? AgeGroupContentRules.PriorityExplicit
                : (!c.AgeGroups.Any() ? AgeGroupContentRules.PriorityAllGroups : AgeGroupContentRules.PriorityOther))
            .ThenByDescending(c => c.PublishedAt)
            .ThenByDescending(c => c.Id);
    }

    /// <summary>فیلتر و ترتیب رده‌ی سنی با هم (کوتاه‌نویسی برای فهرست‌های پیش‌فرض).</summary>
    public static IOrderedQueryable<ContentItem> ForAgeGroup(this IQueryable<ContentItem> query, AgeGroupOption group)
        => query.VisibleForAgeGroup(group).OrderByAgeGroupPriority(group);
}
