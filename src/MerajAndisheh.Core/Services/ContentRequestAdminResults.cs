namespace MerajAndisheh.Core.Services;

/// <summary>نتیجه‌ی ذخیره‌ی وضعیت و یادداشت در پنل.</summary>
public enum ContentRequestUpdateResult
{
    Updated = 0,
    NotFound = 1,
    NoteTooLong = 2
}

/// <summary>نتیجه‌ی لینک‌کردن درخواست به محتوا.</summary>
public enum ContentRequestLinkResult
{
    Linked = 0,
    NotFound = 1,

    /// <summary>وضعیت درخواست «انجام‌شده» نیست.</summary>
    NotDone = 2,

    /// <summary>محتوا موجود یا منتشرشده نیست.</summary>
    ContentNotFound = 3
}
