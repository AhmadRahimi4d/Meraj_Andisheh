namespace MerajAndisheh.Core.Services;

/// <summary>
/// درخت موضوعاتِ فعال برای مگامنو، فیلتر و نوار مسیر (بخش‌های ۳.۸ و ۸.۱). فقط‌خواندنی و بدون دیتابیس.
/// موضوع غیرفعال و همه‌ی زیرمجموعه‌هایش دیده نمی‌شوند.
/// </summary>
public sealed class TopicTree
{
    private readonly Dictionary<int, TopicNode> _byId;
    private readonly Dictionary<int, List<TopicNode>> _children;
    private readonly Dictionary<int, IReadOnlySet<int>> _descendantsInclusive;

    private TopicTree(IReadOnlyList<TopicTreeEntry> entries)
    {
        Entries = entries;
        _byId = entries.ToDictionary(e => e.Node.Id, e => e.Node);

        _children = new Dictionary<int, List<TopicNode>>();
        foreach (var entry in entries)
        {
            var parentId = entry.Node.ParentId;
            if (parentId is int p && p != entry.Node.Id && _byId.ContainsKey(p))
            {
                if (!_children.TryGetValue(p, out var list)) _children[p] = list = [];
                list.Add(entry.Node);
            }
        }

        Roots = entries
            .Where(e => e.Depth == 0)
            .Select(e => e.Node)
            .ToList();

        var nodes = entries.Select(e => e.Node).ToList();
        _descendantsInclusive = nodes.ToDictionary(
            n => n.Id,
            n =>
            {
                var set = new HashSet<int>(TopicTreeRules.DescendantIds(nodes, n.Id)) { n.Id };
                return (IReadOnlySet<int>)set;
            });
    }

    public static TopicTree Empty { get; } = new([]);

    /// <summary>درخت مسطح (والد پیش از فرزندان) با عمق هر گره.</summary>
    public IReadOnlyList<TopicTreeEntry> Entries { get; }

    public IReadOnlyList<TopicNode> Roots { get; }

    public bool IsEmpty => Entries.Count == 0;

    /// <param name="nodes">همه‌ی موضوعات (فعال و غیرفعال).</param>
    /// <param name="inactiveIds">شناسه‌ی موضوعات غیرفعال؛ این‌ها و نوادگانشان کنار گذاشته می‌شوند.</param>
    public static TopicTree Build(IEnumerable<TopicNode> nodes, IEnumerable<int>? inactiveIds = null)
    {
        var all = nodes.ToList();

        var hidden = new HashSet<int>();
        foreach (var id in inactiveIds ?? [])
        {
            hidden.Add(id);
            hidden.UnionWith(TopicTreeRules.DescendantIds(all, id));
        }

        var visible = all.Where(n => !hidden.Contains(n.Id)).ToList();
        return new TopicTree(TopicTreeRules.Flatten(visible));
    }

    public TopicNode? Find(int id) => _byId.GetValueOrDefault(id);

    public bool Contains(int id) => _byId.ContainsKey(id);

    public IReadOnlyList<TopicNode> ChildrenOf(int id)
        => _children.TryGetValue(id, out var list) ? list : [];

    /// <summary>مسیر از ریشه تا خود موضوع (برای نوار مسیر)؛ برای شناسه‌ی نامعتبر خالی.</summary>
    public IReadOnlyList<TopicNode> PathTo(int id)
    {
        var path = new List<TopicNode>();
        var seen = new HashSet<int>();
        var current = Find(id);

        while (current is not null && seen.Add(current.Id))
        {
            path.Add(current);
            current = current.ParentId is int p ? Find(p) : null;
        }

        path.Reverse();
        return path;
    }

    /// <summary>خود موضوع و همه‌ی نوادگانش (انتخاب والد، محتوای زیرموضوع‌ها را هم می‌آورد؛ بخش ۳.۸).</summary>
    public IReadOnlySet<int> IdsWithDescendants(int id)
        => _descendantsInclusive.TryGetValue(id, out var set) ? set : new HashSet<int>();

    /// <summary>اجتماع <see cref="IdsWithDescendants(int)"/> چند موضوع (درون یک گروه فیلتر «یا» است).</summary>
    public IReadOnlySet<int> IdsWithDescendants(IEnumerable<int> ids)
    {
        var result = new HashSet<int>();
        foreach (var id in ids) result.UnionWith(IdsWithDescendants(id));
        return result;
    }
}
