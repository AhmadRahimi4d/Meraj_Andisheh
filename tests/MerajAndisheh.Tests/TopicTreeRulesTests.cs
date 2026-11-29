using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>درخت موضوعات: ترتیب، عمق، نوادگان و جلوگیری از حلقه (معیارهای مرحله‌ی ۸).</summary>
public class TopicTreeRulesTests
{
    // درخت سه‌سطحی: A(ترتیب ۲) با A1 و A1a، و B(ترتیب ۱) با B1
    private static readonly TopicNode[] ThreeLevels =
    [
        new(1, null, "A", 2),
        new(2, null, "B", 1),
        new(3, 1, "A1", 1),
        new(4, 3, "A1a", 1),
        new(5, 2, "B1", 1),
    ];

    [Fact]
    public void Flatten_ThreeLevelTree_IsDepthFirstBySortOrder()
    {
        var result = TopicTreeRules.Flatten(ThreeLevels);

        Assert.Equal(new[] { 2, 5, 1, 3, 4 }, result.Select(e => e.Node.Id));
        Assert.Equal(new[] { 0, 1, 0, 1, 2 }, result.Select(e => e.Depth));
    }

    [Fact]
    public void Flatten_SameSortOrder_FallsBackToNameThenId()
    {
        TopicNode[] nodes = [new(3, null, "ب", 1), new(1, null, "الف", 1), new(2, null, "الف", 1)];

        var result = TopicTreeRules.Flatten(nodes);

        Assert.Equal(new[] { 1, 2, 3 }, result.Select(e => e.Node.Id));
    }

    [Fact]
    public void Flatten_NodeWithMissingParent_IsTreatedAsRoot()
    {
        TopicNode[] nodes = [new(1, null, "A", 1), new(2, 99, "یتیم", 2)];

        var result = TopicTreeRules.Flatten(nodes);

        Assert.Equal(2, result.Count);
        Assert.Equal(0, result.Single(e => e.Node.Id == 2).Depth);
    }

    [Fact]
    public void Flatten_CorruptCyclicData_DoesNotHang_AndKeepsEveryNode()
    {
        TopicNode[] nodes = [new(1, 2, "A", 1), new(2, 1, "B", 1), new(3, null, "C", 1)];

        var result = TopicTreeRules.Flatten(nodes);

        Assert.Equal(3, result.Count);
        Assert.Equal(new[] { 1, 2, 3 }, result.Select(e => e.Node.Id).OrderBy(i => i));
    }

    [Fact]
    public void Flatten_EmptyInput_GivesEmptyList()
    {
        Assert.Empty(TopicTreeRules.Flatten([]));
    }

    [Fact]
    public void DescendantIds_IncludeChildrenAndGrandchildren_ButNotTheTopicItself()
    {
        var result = TopicTreeRules.DescendantIds(ThreeLevels, 1);

        Assert.Equal(new[] { 3, 4 }, result.OrderBy(i => i));
    }

    [Fact]
    public void DescendantIds_OfALeaf_IsEmpty()
    {
        Assert.Empty(TopicTreeRules.DescendantIds(ThreeLevels, 4));
    }

    [Theory]
    [InlineData(1, null, true)]   // به ریشه بردن همیشه مجاز است
    [InlineData(4, 2, true)]      // زیرشاخه (A1a) به والد دیگر (B) = معیار مرحله‌ی ۸
    [InlineData(3, 2, true)]
    [InlineData(1, 2, true)]      // ریشه‌ای زیر ریشه‌ی دیگر
    [InlineData(1, 1, false)]     // خودش
    [InlineData(1, 3, false)]     // فرزند خودش
    [InlineData(1, 4, false)]     // نوه‌ی خودش
    [InlineData(3, 4, false)]     // فرزند خودش
    public void CanMoveUnder_RejectsSelfAndDescendants(int topicId, int? newParentId, bool expected)
    {
        Assert.Equal(expected, TopicTreeRules.CanMoveUnder(ThreeLevels, topicId, newParentId));
    }
}
