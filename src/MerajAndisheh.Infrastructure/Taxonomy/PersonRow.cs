namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>یک شخصیت؛ PhotoUrl نشانی عمومی عکس (/media/...) یا خالی اگر عکس ندارد.</summary>
public sealed record PersonRow(int Id, string Name, string Slug, string? Bio, string? PhotoUrl, int ContentCount);
