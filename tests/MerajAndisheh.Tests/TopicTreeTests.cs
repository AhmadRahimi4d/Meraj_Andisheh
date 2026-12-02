using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۲: درخت موضوعات فعال (مگامنو، فیلتر، نوار مسیر).</summary>
public class TopicTreeTests
{
    // 1 تاریخ ← 2 ایران معاصر ← 3 انقلاب؛ 4 رسانه؛ 5 غیرفعال ← 6 زیرِ غیرفعال
    private static readonly TopicNode[] Nodes =
    [
        new(1, null, "تاریخ", 1),
        new(2, 1, "ایران معاصر", 1),
        new(3, 2, "انقلاب", 1),
        new(4, null, "رسانه", 2),
        new(5, null, "غیرفعال", 3),
        new(6, 5, "زیرِ غیرفعال", 1)
    ];

    private static TopicTree Build() => TopicTree.Build(Nodes, new[] { 5 });

    [Fact]
    public void InactiveTopic_AndItsDescendants_AreHidden()
    {
        var tree = Build();

        Assert.False(tree.Contains(5));
        Assert.False(tree.Contains(6));
        Assert.Equal(4, tree.Entries.Count);
    }

    [Fact]
    public void Roots_AreSortedByOrder()
    {
        Assert.Equal(new[] { 1, 4 }, Build().Roots.Select(n => n.Id).ToArray());
    }

    [Fact]
    public void Children_AreListedUnderTheirParent()
    {
        var tree = Build();

        Assert.Equal(new[] { 2 }, tree.ChildrenOf(1).Select(n => n.Id).ToArray());
        Assert.Empty(tree.ChildrenOf(3));
        Assert.Empty(tree.ChildrenOf(999));
    }

    [Fact]
    public void SelectingAParent_IncludesAllDescendants()
    {
        var tree = Build();

        Assert.True(tree.IdsWithDescendants(1).SetEquals(new[] { 1, 2, 3 }));
        Assert.True(tree.IdsWithDescendants(3).SetEquals(new[] { 3 }));
    }

    [Fact]
    public void SelectingSeveralTopics_IsTheUnion()
    {
        var ids = Build().IdsWithDescendants(new[] { 1, 4 });

        Assert.True(ids.SetEquals(new[] { 1, 2, 3, 4 }));
    }

    [Fact]
    public void UnknownOrHiddenTopic_HasNoIds()
    {
        var tree = Build();

        Assert.Empty(tree.IdsWithDescendants(999));
        Assert.Empty(tree.IdsWithDescendants(5));
    }

    [Fact]
    public void PathTo_GoesFromRootToTopic()
    {
        var path = Build().PathTo(3);

        Assert.Equal(new[] { "تاریخ", "ایران معاصر", "انقلاب" }, path.Select(n => n.Name).ToArray());
        Assert.Empty(Build().PathTo(999));
    }

    [Fact]
    public void EmptyTree_IsEmpty()
    {
        Assert.True(TopicTree.Empty.IsEmpty);
        Assert.Empty(TopicTree.Empty.Roots);
    }
}
