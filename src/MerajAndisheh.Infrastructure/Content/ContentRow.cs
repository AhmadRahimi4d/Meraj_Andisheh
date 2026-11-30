using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>یک سطر از فهرست محتوا در پنل.</summary>
public sealed record ContentRow(
    int Id,
    string Title,
    string Slug,
    ContentFormat Format,
    ContentStatus Status,
    DateTime UpdatedAt,
    DateTime? PublishedAt);
