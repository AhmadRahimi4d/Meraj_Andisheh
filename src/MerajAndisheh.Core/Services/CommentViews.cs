using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// یک نظر برای نمایش زیر محتوا. AuthorName خالی یعنی حساب حذف شده («کاربر حذف‌شده»).
/// IsPending: هنوز تأیید نشده (فقط نویسنده و مدیر می‌بینند). IsOwn: نظر خود بیننده است.
/// </summary>
public sealed record CommentView(int Id, string? AuthorName, string Body, DateTime CreatedAt, bool IsPending, bool IsOwn);

/// <summary>یک ردیف پنل نظرات: نظر + محتوا + نویسنده + تعداد گزارش‌های باز.</summary>
public sealed record CommentAdminRow(
    int Id,
    string ContentTitle,
    string? ContentSlug,
    string? AuthorName,
    string? AuthorAgeGroupName,
    string Body,
    CommentStatus Status,
    DateTime CreatedAt,
    int ReportCount);

/// <summary>یک گزارش در پنل: نظر گزارش‌شده، گزارش‌دهنده و دلیل.</summary>
public sealed record CommentReportRow(
    int ReportId,
    int CommentId,
    string ContentTitle,
    string CommentBody,
    CommentStatus CommentStatus,
    string? ReporterName,
    string Reason,
    DateTime CreatedAt);

public sealed record BlockedWordRow(int Id, string Word);
