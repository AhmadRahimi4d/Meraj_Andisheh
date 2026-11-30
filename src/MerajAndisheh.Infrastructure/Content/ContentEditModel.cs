using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>همه‌ی داده‌ی یک محتوا برای پر کردن فرم ویرایش (ThumbnailUrl نشانی عمومی تصویر شاخص است).</summary>
public sealed record ContentEditModel(
    int Id,
    string Title,
    string Slug,
    string Summary,
    ContentFormat Format,
    string? Body,
    int? ImpactLevelId,
    int? ReadWatchMinutes,
    bool IsFeatured,
    ContentStatus Status,
    string? ThumbnailUrl,
    IReadOnlyList<ContentFileRow> Files,
    IReadOnlyList<ContentSourceRow> Sources,
    IReadOnlyList<int> TopicIds,
    IReadOnlyList<int> TagIds,
    IReadOnlyList<int> PersonIds,
    IReadOnlyList<int> AgeGroupIds);
