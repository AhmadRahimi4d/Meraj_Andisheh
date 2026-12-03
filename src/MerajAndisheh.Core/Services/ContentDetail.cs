using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// همه‌ی اطلاعات صفحه‌ی جزئیات یک محتوای منتشرشده (مرحله‌ی ۱۳). نام موضوع‌ها از درخت موضوعات فعال می‌آید؛
/// اینجا فقط شناسه‌ی موضوع‌هاست. شمارنده‌ها عمداً در این مدل نیستند (تعداد بازدید نمایش داده نمی‌شود).
/// </summary>
public sealed record ContentDetail(
    int Id,
    string Title,
    string Slug,
    string Summary,
    string? Body,
    ContentFormat Format,
    string? ImpactLevelName,
    DateTime? PublishedAt,
    int? ReadWatchMinutes,
    string? ThumbnailKey,
    string LanguageCode,
    IReadOnlyList<ContentSourceView> Sources,
    IReadOnlyList<ContentFileView> Files,
    IReadOnlyList<int> TopicIds,
    IReadOnlyList<FilterOption> Tags,
    IReadOnlyList<FilterOption> People);
