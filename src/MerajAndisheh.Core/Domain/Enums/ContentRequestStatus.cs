namespace MerajAndisheh.Core.Domain.Enums;

/// <summary>وضعیت درخواست محتوا (بخش ۳.۱۳ و ۶.۴): ثبت‌شده ← در حال انجام ← انجام‌شده، یا ردشده.</summary>
public enum ContentRequestStatus : byte
{
    Submitted = 1,
    InProgress = 2,
    Done = 3,
    Rejected = 4
}
