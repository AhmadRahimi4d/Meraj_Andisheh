namespace MerajAndisheh.Core.Domain.Entities;

/// <summary>لایک یک کاربر ثبت‌نام‌شده روی یک محتوا (بخش ۶.۴). کلید ترکیبی: UserId + ContentId؛ پس هر کاربر یک لایک دارد.</summary>
public class Like
{
    public int UserId { get; set; }

    public int ContentId { get; set; }

    public DateTime CreatedAt { get; set; }
}
