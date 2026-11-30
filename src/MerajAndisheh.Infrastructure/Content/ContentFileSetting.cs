namespace MerajAndisheh.Infrastructure.Content;

/// <summary>تنظیم یک فایلِ موجود (فعلاً فقط پرچم «قابل دانلود»). برای لینک خارجی نادیده گرفته می‌شود.</summary>
public sealed record ContentFileSetting(int Id, bool IsDownloadable);
