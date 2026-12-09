namespace MerajAndisheh.Core.Domain.Entities;

/// <summary>صفحه‌ی ثابت (/p/{slug}) مثل درباره‌ی ما، تماس، قوانین و حریم خصوصی (بخش ۶.۶).</summary>
public class StaticPage
{
    public int Id { get; set; }

    /// <summary>نشانی یکتا؛ فقط حروف کوچک لاتین، رقم و خط تیره.</summary>
    public string Slug { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    /// <summary>HTML پاک‌سازی‌شده (HtmlSanitizer).</summary>
    public string Body { get; set; } = string.Empty;

    /// <summary>لینک در فوتر نمایش داده شود؟</summary>
    public bool ShowInFooter { get; set; }

    public int SortOrder { get; set; }
}
