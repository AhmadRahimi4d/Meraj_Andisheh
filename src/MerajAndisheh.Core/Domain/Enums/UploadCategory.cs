namespace MerajAndisheh.Core.Domain.Enums;

/// <summary>دسته‌ی فایل آپلودشده (ستون‌های جدول ۳.۴ سند). سقف حجم ویدیو با سایر دسته‌ها فرق دارد.</summary>
public enum UploadCategory : byte
{
    Video = 1,
    Audio = 2,
    Image = 3,
    Document = 4,
    Presentation = 5,
    Archive = 6
}
