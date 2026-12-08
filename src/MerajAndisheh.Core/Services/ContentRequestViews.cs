using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// یک درخواست در فهرست «درخواست‌های من». ResponseNote یادداشت مدیر برای کاربر است.
/// LinkedTitle عنوان محتوای لینک‌شده است؛ LinkedSlug فقط وقتی پر است که آن محتوا منتشرشده و برای رده‌ی سنی کاربر مجاز باشد
/// (وگرنه فقط عنوان نشان داده می‌شود و لینکی نیست).
/// </summary>
public sealed record MyContentRequestView(
    int Id,
    string Title,
    string Description,
    string? Link,
    ContentRequestStatus Status,
    string? ResponseNote,
    string? LinkedTitle,
    string? LinkedSlug,
    DateTime CreatedAt,
    DateTime UpdatedAt);

/// <summary>یک ردیف فهرست درخواست‌ها در پنل. AuthorName خالی یعنی حساب حذف شده.</summary>
public sealed record ContentRequestAdminRow(
    int Id,
    string Title,
    string? AuthorName,
    ContentRequestStatus Status,
    string? LinkedTitle,
    DateTime CreatedAt);

/// <summary>جزئیات یک درخواست در پنل. LinkedSlug فقط برای محتوای منتشرشده پر است.</summary>
public sealed record ContentRequestAdminDetail(
    int Id,
    string Title,
    string Description,
    string? Link,
    ContentRequestStatus Status,
    string? AdminNote,
    string? AuthorName,
    string? AuthorAgeGroupName,
    int? LinkedContentId,
    string? LinkedTitle,
    string? LinkedSlug,
    DateTime CreatedAt,
    DateTime UpdatedAt);

/// <summary>محتوای منتشرشده‌ی پیشنهادی برای لینک‌کردن به یک درخواست.</summary>
public sealed record ContentLinkCandidate(int Id, string Title, string Slug);
