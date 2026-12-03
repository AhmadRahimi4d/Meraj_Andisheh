namespace MerajAndisheh.Core.Services;

/// <summary>
/// «موضوع اصلی» یک محتوا برای ثبت بازدید (بخش ۶.۵): ریشه‌ی اولین موضوعِ محتوا به ترتیب درخت.
/// درخت مسطح، والد را پیش از فرزندان و هر سطح را به ترتیب SortOrder دارد؛ پس «اولین موضوع» همان اولین گره‌ی
/// درخت است که محتوا به آن وصل است. موضوع غیرفعال در درخت نیست و حساب نمی‌شود.
/// </summary>
public static class PrimaryTopicRules
{
    public static int? RootOf(IReadOnlyCollection<int> contentTopicIds, TopicTree tree)
    {
        if (contentTopicIds.Count == 0 || tree.IsEmpty) return null;

        var set = contentTopicIds as ISet<int> ?? contentTopicIds.ToHashSet();

        foreach (var entry in tree.Entries)
        {
            if (!set.Contains(entry.Node.Id)) continue;

            var path = tree.PathTo(entry.Node.Id);
            return path.Count > 0 ? path[0].Id : entry.Node.Id;
        }

        return null;
    }
}
