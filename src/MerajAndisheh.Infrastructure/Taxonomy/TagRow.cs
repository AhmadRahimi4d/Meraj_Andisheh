namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>یک برچسب با تعداد محتوایی که به آن وصل است.</summary>
public sealed record TagRow(int Id, string Name, string Slug, int ContentCount);
