namespace MerajAndisheh.Web.Browsing;

/// <summary>داده‌ی صفحه‌بندی: صفحه‌ی فعلی، تعداد صفحه‌ها و سازنده‌ی نشانی هر صفحه.</summary>
public sealed record PagerModel(int Page, int TotalPages, Func<int, string> UrlFor);
