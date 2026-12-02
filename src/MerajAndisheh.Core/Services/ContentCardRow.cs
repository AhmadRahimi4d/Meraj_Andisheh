using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>یک کارت محتوا در بانک محتوا (فقط فیلدهای لازم برای کارت).</summary>
public sealed record ContentCardRow(
    int Id,
    string Title,
    string Slug,
    string Summary,
    ContentFormat Format,
    string? ThumbnailKey,
    int? ReadWatchMinutes,
    DateTime? PublishedAt);
