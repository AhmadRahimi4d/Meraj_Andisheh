namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>یک سطر از درخت موضوعات (به ترتیب نمایش)؛ Depth عمق است (ریشه = ۰).</summary>
public sealed record TopicRow(
    int Id,
    int? ParentId,
    int Depth,
    string Name,
    string Slug,
    string? Icon,
    int SortOrder,
    bool IsActive,
    int ChildCount,
    int ContentCount);
