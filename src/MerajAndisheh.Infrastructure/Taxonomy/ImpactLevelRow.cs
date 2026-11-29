namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>یک سطح اثرگذاری با تعداد محتوایی که از آن استفاده می‌کند.</summary>
public sealed record ImpactLevelRow(int Id, string Name, int SortOrder, int ContentCount);
