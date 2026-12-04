namespace MerajAndisheh.Web.Models.Account;

/// <summary>
/// فرم حذف حساب. حساب دارای رمز: Confirmation همان رمز عبور است؛
/// حساب بدون رمز (ثبت‌نام با موبایل): Confirmation همان نام نمایشی که باید دقیقاً نوشته شود.
/// </summary>
public class DeleteAccountInput
{
    public string? Confirmation { get; set; }
}
