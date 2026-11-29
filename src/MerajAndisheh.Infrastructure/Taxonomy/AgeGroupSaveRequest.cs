namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>ویرایش رده‌ی سنی (رده‌ی جدید ساخته نمی‌شود و حذف هم ندارد؛ فقط ویرایش و غیرفعال‌سازی).</summary>
public sealed record AgeGroupSaveRequest(int Id, string? Name, int MinAge, int? MaxAge, string? ThemeKey, int SortOrder, bool IsActive);
