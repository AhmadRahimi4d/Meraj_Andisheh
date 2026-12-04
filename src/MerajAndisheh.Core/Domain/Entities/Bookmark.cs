namespace MerajAndisheh.Core.Domain.Entities;

/// <summary>علاقه‌مندی (نشان‌کردن) یک محتوا توسط کاربر ثبت‌نام‌شده (بخش ۶.۴). کلید ترکیبی: UserId + ContentId.</summary>
public class Bookmark
{
    public int UserId { get; set; }

    public int ContentId { get; set; }

    public DateTime CreatedAt { get; set; }
}
