namespace MerajAndisheh.Web.Browsing;

/// <summary>یک چیپ «فیلتر فعال»: متن نمایشی و نشانی صفحه بعد از حذف همان فیلتر.</summary>
public sealed record ActiveFilterChip(string Label, string RemoveUrl);
