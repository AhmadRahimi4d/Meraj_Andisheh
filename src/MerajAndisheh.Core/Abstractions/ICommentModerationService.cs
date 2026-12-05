using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>نظارت بر نظرات در پنل (کلید comments.moderate): صف، تأیید، پنهان‌کردن، حذف، گزارش‌ها و کلمات ممنوع.</summary>
public interface ICommentModerationService
{
    /// <summary>نظرها با فیلتر وضعیت (در انتظار پیش‌فرض)، قدیمی‌ترین اول در صف و جدیدترین اول در بقیه.</summary>
    Task<PagedResult<CommentAdminRow>> GetCommentsAsync(CommentStatus status, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>تعداد نظرهای در انتظار (نشان صف).</summary>
    Task<int> CountPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>نظر را منتشر می‌کند (تأیید در انتظار یا بازگرداندن پنهان‌شده). false اگر نظر نبود.</summary>
    Task<bool> ApproveAsync(int commentId, int moderatorId, CancellationToken cancellationToken = default);

    /// <summary>نظر را پنهان می‌کند (از سایت برداشته می‌شود ولی در پنل می‌ماند). false اگر نظر نبود.</summary>
    Task<bool> HideAsync(int commentId, int moderatorId, CancellationToken cancellationToken = default);

    /// <summary>حذف واقعی (فقط مدیر کل؛ صفحه بررسی می‌کند). گزارش‌های آن هم می‌رود.</summary>
    Task<bool> DeleteAsync(int commentId, CancellationToken cancellationToken = default);

    Task<PagedResult<CommentReportRow>> GetReportsAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>گزارش‌های یک نظر را می‌بندد (نظر بی‌اشکال تشخیص داده شد). تعداد گزارش حذف‌شده.</summary>
    Task<int> DismissReportsAsync(int commentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BlockedWordRow>> GetBlockedWordsAsync(CancellationToken cancellationToken = default);

    /// <summary>کلمه‌ی ممنوع (نرمال‌شده، یکتا) را اضافه می‌کند. false اگر نامعتبر یا تکراری باشد.</summary>
    Task<bool> AddBlockedWordAsync(string? word, CancellationToken cancellationToken = default);

    Task<bool> RemoveBlockedWordAsync(int id, CancellationToken cancellationToken = default);
}
