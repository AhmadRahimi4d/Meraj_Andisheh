using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۳: موضوع اصلی بازدید = ریشه‌ی اولین موضوع به ترتیب درخت (بخش ۶.۵).</summary>
public class PrimaryTopicRulesTests
{
    // ۱ تاریخ (۱۱ ایران معاصر)، ۲ رسانه، ۳ اقتصاد، ۴ غیرفعال (با فرزند ۱۲)
    private static TopicTree Tree() => TopicTree.Build(
    [
        new TopicNode(1, null, "تاریخ", 1),
        new TopicNode(11, 1, "ایران معاصر", 1),
        new TopicNode(2, null, "رسانه", 2),
        new TopicNode(3, null, "اقتصاد", 3),
        new TopicNode(4, null, "غیرفعال", 4),
        new TopicNode(12, 4, "زیر غیرفعال", 1)
    ], inactiveIds: [4]);

    [Fact]
    public void SubTopic_ResolvesToItsRoot() => Assert.Equal(1, PrimaryTopicRules.RootOf([11], Tree()));

    [Fact]
    public void FirstTopicByTreeOrder_Wins()
        => Assert.Equal(2, PrimaryTopicRules.RootOf([3, 2], Tree())); // رسانه در درخت جلوتر از اقتصاد است

    [Fact]
    public void ParentBeforeChildren_AndRootIsReturned()
        => Assert.Equal(1, PrimaryTopicRules.RootOf([2, 11], Tree())); // تاریخ/ایران معاصر پیش از رسانه

    [Fact]
    public void InactiveOrUnknownTopics_AreIgnored()
    {
        Assert.Null(PrimaryTopicRules.RootOf([4, 12, 999], Tree()));
        Assert.Equal(3, PrimaryTopicRules.RootOf([12, 3], Tree()));
    }

    [Fact]
    public void NoTopics_ReturnsNull()
    {
        Assert.Null(PrimaryTopicRules.RootOf([], Tree()));
        Assert.Null(PrimaryTopicRules.RootOf([1], TopicTree.Empty));
    }
}
