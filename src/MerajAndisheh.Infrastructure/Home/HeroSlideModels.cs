namespace MerajAndisheh.Infrastructure.Home;

/// <summary>یک اسلاید در فهرست پنل. ImageUrl نشانی عمومی تصویر (/media/...) است.</summary>
public sealed record HeroSlideRow(
    int Id,
    string Title,
    string? Subtitle,
    string? ImageUrl,
    string? LinkUrl,
    int SortOrder,
    bool IsActive,
    int? AgeGroupId,
    string? AgeGroupName);

/// <summary>درخواست ذخیره‌ی اسلاید. Id خالی = اسلاید جدید (تصویر الزامی است). Image فقط وقتی انتخاب شده پر است.</summary>
public sealed record HeroSlideSaveRequest(
    int? Id,
    string? Title,
    string? Subtitle,
    string? LinkUrl,
    int? AgeGroupId,
    bool IsActive,
    Stream? Image,
    string? ImageFileName);
