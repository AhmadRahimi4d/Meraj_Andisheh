using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Web.Browsing;

/// <summary>داده‌ی نمایش یک گره‌ی درخت موضوع در فیلتر (بازگشتی؛ Selected = موضوع‌های انتخاب‌شده).</summary>
public sealed record TopicTreeNodeModel(TopicTree Tree, TopicNode Node, IReadOnlySet<int> Selected);
