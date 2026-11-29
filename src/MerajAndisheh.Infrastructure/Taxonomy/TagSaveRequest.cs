namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>ساخت (Id خالی) یا ویرایش برچسب.</summary>
public sealed record TagSaveRequest(int? Id, string? Name);
