namespace MerajAndisheh.Core.Services;

/// <summary>
/// قواعد درخت موضوعات (بخش‌های ۳.۸ و ۶.۲): ترتیب نمایش، زیرشاخه‌ها و جلوگیری از حلقه هنگام تغییر والد.
/// عمق در داده نامحدود است. منطق خالص و بدون دیتابیس.
/// </summary>
public static class TopicTreeRules
{
    /// <summary>
    /// درخت را به فهرستی مسطح و پیمایش عمق‌اول تبدیل می‌کند؛ هر والد پیش از فرزندانش می‌آید و
    /// هم‌ردیف‌ها به ترتیب (ترتیب نمایش، نام، شناسه) هستند. گره‌ای که والدش وجود ندارد مثل ریشه دیده می‌شود.
    /// </summary>
    public static IReadOnlyList<TopicTreeEntry> Flatten(IEnumerable<TopicNode> nodes)
    {
        var all = nodes.ToList();
        var ids = all.Select(n => n.Id).ToHashSet();

        var childrenByParent = all
            .Where(n => n.ParentId is not null && ids.Contains(n.ParentId.Value) && n.ParentId != n.Id)
            .GroupBy(n => n.ParentId!.Value)
            .ToDictionary(g => g.Key, g => Sorted(g));

        var roots = Sorted(all.Where(n => n.ParentId is null || !ids.Contains(n.ParentId.Value) || n.ParentId == n.Id));

        var result = new List<TopicTreeEntry>(all.Count);
        var visited = new HashSet<int>();

        void Visit(TopicNode node, int depth)
        {
            if (!visited.Add(node.Id)) return; // محافظ در برابر داده‌ی حلقه‌دار
            result.Add(new TopicTreeEntry(node, depth));

            if (childrenByParent.TryGetValue(node.Id, out var children))
            {
                foreach (var child in children) Visit(child, depth + 1);
            }
        }

        foreach (var root in roots) Visit(root, 0);

        // گره‌های حلقه‌دار (اگر داده‌ی خراب وجود داشته باشد) گم نشوند
        foreach (var node in Sorted(all.Where(n => !visited.Contains(n.Id)))) Visit(node, 0);

        return result;
    }

    /// <summary>شناسه‌ی همه‌ی نوادگان یک موضوع (فرزندان، نوه‌ها و ...) بدون خود موضوع.</summary>
    public static IReadOnlySet<int> DescendantIds(IEnumerable<TopicNode> nodes, int topicId)
    {
        var childrenByParent = nodes
            .Where(n => n.ParentId is not null)
            .GroupBy(n => n.ParentId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(n => n.Id).ToList());

        var result = new HashSet<int>();
        var queue = new Queue<int>();
        queue.Enqueue(topicId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!childrenByParent.TryGetValue(current, out var children)) continue;

            foreach (var child in children)
            {
                if (child != topicId && result.Add(child)) queue.Enqueue(child);
            }
        }

        return result;
    }

    /// <summary>
    /// آیا می‌شود موضوع را زیر والد جدید برد؟ والد خالی (ریشه) همیشه مجاز است؛ والد نباید خودِ موضوع
    /// یا یکی از نوادگانش باشد.
    /// </summary>
    public static bool CanMoveUnder(IEnumerable<TopicNode> nodes, int topicId, int? newParentId)
    {
        if (newParentId is null) return true;
        if (newParentId == topicId) return false;

        return !DescendantIds(nodes, topicId).Contains(newParentId.Value);
    }

    private static List<TopicNode> Sorted(IEnumerable<TopicNode> nodes)
        => nodes.OrderBy(n => n.SortOrder).ThenBy(n => n.Name, StringComparer.Ordinal).ThenBy(n => n.Id).ToList();
}
