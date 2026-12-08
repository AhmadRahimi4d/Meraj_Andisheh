namespace MerajAndisheh.Web.Models.Requests;

/// <summary>فرم ثبت درخواست محتوا (/requests): عنوان، توضیح و لینک اختیاری. اعتبارسنجی در ContentRequestRules است.</summary>
public class ContentRequestInput
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Link { get; set; }
}
