namespace MerajAndisheh.Web.Models.Admin;

/// <summary>
/// فرم ورود هوشمند: متن چسبانده‌شده و انتخاب‌های پیش‌نمایش. Create* شماره‌ی «پیشنهاد ساخت»هایی است که مدیر تیک زده.
/// PreviewHash اثر انگشت متنِ پیش‌نمایش‌شده است؛ اگر بعد از پیش‌نمایش متن عوض شود، ساخت رد می‌شود (شماره‌ها دیگر معتبر نیست).
/// </summary>
public class SmartImportForm
{
    public string? RawText { get; set; }
    public string? PreviewHash { get; set; }

    public List<int> CreateTopics { get; set; } = [];
    public List<int> CreateTags { get; set; } = [];
    public List<int> CreatePeople { get; set; } = [];
}
