namespace MerajAndisheh.Core.Domain.Entities;

/// <summary>گزارش یک کاربر درباره‌ی یک نظر (دکمه‌ی «گزارش»). با حذف حساب گزارش‌دهنده، UserId خالی می‌شود.</summary>
public class CommentReport
{
    public int Id { get; set; }

    public int CommentId { get; set; }

    public int? UserId { get; set; }

    public string Reason { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
