namespace MerajAndisheh.Core.Services;

/// <summary>نتیجه‌ی ثبت درخواست. نام هر مقدار (جز Created) کلید پیام خطا در resx است: Requests.Error.{Status}.</summary>
public enum ContentRequestSubmitStatus
{
    Created = 0,
    UserNotFound = 1,
    TitleEmpty = 2,
    TitleTooLong = 3,
    DescriptionEmpty = 4,
    DescriptionTooLong = 5,
    LinkInvalid = 6,

    /// <summary>سقف ۳ درخواست باز.</summary>
    LimitReached = 7
}

public sealed record ContentRequestSubmitResult(ContentRequestSubmitStatus Status, int? RequestId = null);
