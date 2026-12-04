namespace MerajAndisheh.Core.Services;

public enum AccountDeletionResult
{
    Deleted = 0,
    NotFound = 1,

    /// <summary>حساب همکار یا مدیر کل را فقط مدیر کل مدیریت می‌کند؛ حذف خودخدمت برای اعضاست.</summary>
    NotAllowed = 2,

    Failed = 3
}
