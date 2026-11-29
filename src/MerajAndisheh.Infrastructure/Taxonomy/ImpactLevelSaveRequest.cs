namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>ساخت (Id خالی) یا ویرایش سطح اثرگذاری.</summary>
public sealed record ImpactLevelSaveRequest(int? Id, string? Name, int SortOrder);
