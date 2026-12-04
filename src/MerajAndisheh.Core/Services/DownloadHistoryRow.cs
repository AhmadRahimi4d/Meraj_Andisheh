namespace MerajAndisheh.Core.Services;

/// <summary>
/// یک ردیف «تاریخچه‌ی دانلودها» در پروفایل. ContentSlug فقط وقتی پر است که محتوا هنوز منتشرشده و برای رده‌ی سنی مجاز باشد
/// (لینک می‌شود)؛ FileName وقتی فایل بعداً از محتوا حذف شده خالی است.
/// </summary>
public sealed record DownloadHistoryRow(DateTime OccurredAt, string ContentTitle, string? ContentSlug, string? FileName);
