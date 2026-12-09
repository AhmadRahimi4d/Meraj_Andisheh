namespace MerajAndisheh.Infrastructure.StaticPages;

/// <summary>یک صفحه‌ی ثابت در فهرست پنل.</summary>
public sealed record StaticPageRow(int Id, string Slug, string Title, bool ShowInFooter, int SortOrder);

/// <summary>صفحه‌ی ثابت برای ویرایش (با متن).</summary>
public sealed record StaticPageEdit(int Id, string Slug, string Title, string Body, bool ShowInFooter);

/// <summary>درخواست ذخیره‌ی صفحه‌ی ثابت. Id خالی = صفحه‌ی جدید.</summary>
public sealed record StaticPageSaveRequest(int? Id, string? Slug, string? Title, string? Body, bool ShowInFooter);
