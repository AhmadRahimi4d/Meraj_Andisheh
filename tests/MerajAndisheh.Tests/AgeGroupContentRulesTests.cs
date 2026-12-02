using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۱: مثال A/B/C بخش ۳.۲ سند (نسخه‌ی خالص، بدون دیتابیس).</summary>
public class AgeGroupContentRulesTests
{
    private static readonly AgeGroupOption Child = new(1, "child", "کودک", 7, 11, "playful", 1);
    private static readonly AgeGroupOption Teen = new(2, "teen", "نوجوان", 12, 15, "modern", 2);
    private static readonly AgeGroupOption Youth = new(3, "youth", "جوان", 16, 20, "modern", 3);
    private static readonly AgeGroupOption Adult = new(4, "adult", "بزرگسال", 21, null, "editorial", 4);

    private sealed record Item(string Name, int[] Targets, DateTime PublishedAt);

    // A (هدف: نوجوان و جوان)، B (هدف: بزرگسال)، C (بدون هدف = همه)؛ B جدیدتر از C و C جدیدتر از A
    private static readonly Item A = new("A", [Teen.Id, Youth.Id], new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    private static readonly Item B = new("B", [Adult.Id], new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));
    private static readonly Item C = new("C", [], new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));

    private static string Order(AgeGroupOption group)
        => string.Join("", AgeGroupContentRules.Arrange(new[] { A, B, C }, group, i => i.Targets, i => i.PublishedAt).Select(i => i.Name));

    [Fact]
    public void Child_SeesOnlyC() => Assert.Equal("C", Order(Child));

    [Fact]
    public void Teen_OrderIs_A_C_B() => Assert.Equal("ACB", Order(Teen));

    [Fact]
    public void Youth_OrderIs_A_C_B() => Assert.Equal("ACB", Order(Youth));

    [Fact]
    public void Adult_OrderIs_B_C_A() => Assert.Equal("BCA", Order(Adult));

    [Fact]
    public void Child_SeesContentTargetedAtChild_AndContentForAllGroups()
    {
        var forChild = new Item("D", [Child.Id], new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc));

        var result = AgeGroupContentRules.Arrange(new[] { A, B, C, forChild }, Child, i => i.Targets, i => i.PublishedAt);

        Assert.Equal(new[] { "C", "D" }, result.Select(i => i.Name).ToArray());
    }

    [Fact]
    public void WithinTheSamePriorityGroup_NewestComesFirst()
    {
        var older = new Item("older", [Adult.Id], new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var newer = new Item("newer", [Adult.Id], new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc));

        var result = AgeGroupContentRules.Arrange(new[] { older, newer }, Adult, i => i.Targets, i => i.PublishedAt);

        Assert.Equal(new[] { "newer", "older" }, result.Select(i => i.Name).ToArray());
    }
}
