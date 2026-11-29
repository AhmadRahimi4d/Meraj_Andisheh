namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>ساخت (Id خالی) یا ویرایش موضوع. نشانی (slug) هنگام ساخت ساخته می‌شود و با تغییر نام عوض نمی‌شود.</summary>
public sealed record TopicSaveRequest(int? Id, int? ParentId, string? Name, string? Icon, int SortOrder, bool IsActive);
