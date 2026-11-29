namespace MerajAndisheh.Core.Services;

/// <summary>یک موضوع به‌شکل ساده برای قواعد درخت (بدون وابستگی به دیتابیس).</summary>
public sealed record TopicNode(int Id, int? ParentId, string Name, int SortOrder);
