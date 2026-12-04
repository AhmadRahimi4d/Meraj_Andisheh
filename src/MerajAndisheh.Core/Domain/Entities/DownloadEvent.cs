using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Domain.Entities;

/// <summary>
/// یک دانلود موفق (بخش ۶.۵ سند). هر دانلود موفق دقیقاً یک رویداد می‌سازد و DownloadCount محتوا را یکی زیاد می‌کند.
/// آمار (مراحل ۱۹ و ۲۷) و «تاریخچه‌ی دانلود» پروفایل (مرحله‌ی ۱۵) از همین جدول ساخته می‌شود.
/// </summary>
public class DownloadEvent
{
    public long Id { get; set; }

    public DownloadKind Kind { get; set; }

    public int ContentId { get; set; }

    /// <summary>فایل دانلودشده؛ برای استوری خالی است و با حذف فایل از محتوا خالی می‌شود.</summary>
    public int? FileId { get; set; }

    /// <summary>دانلود فقط برای کاربر ثبت‌نام‌شده است؛ پس از حذف حساب (بخش ۶.۷) خالی می‌شود.</summary>
    public int? UserId { get; set; }

    /// <summary>رده‌ی سنی مؤثر در لحظه‌ی دانلود.</summary>
    public int? AgeGroupId { get; set; }

    public DateTime OccurredAt { get; set; }
}
