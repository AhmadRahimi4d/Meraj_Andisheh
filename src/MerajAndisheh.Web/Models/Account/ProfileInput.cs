namespace MerajAndisheh.Web.Models.Account;

/// <summary>فرم ویرایش مشخصات در پروفایل: نام نمایشی و رده‌ی سنی.</summary>
public class ProfileInput
{
    public string? DisplayName { get; set; }
    public int? AgeGroupId { get; set; }
}
