namespace MerajAndisheh.Core.Domain.Enums;

/// <summary>وضعیت نظر (بخش ۶.۴): در انتظار تأیید، منتشرشده، پنهان.</summary>
public enum CommentStatus : byte
{
    Pending = 1,
    Published = 2,
    Hidden = 3
}
