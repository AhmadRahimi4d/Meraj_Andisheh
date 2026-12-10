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
    IReadOnlyList<int> AgeGroupIds,
    IReadOnlyList<string> AgeGroupNames);

/// <summary>درخواست ذخیره‌ی اسلاید. Id خالی = اسلاید جدید (تصویر الزامی است). AgeGroupIds خالی = برای همه‌ی رده‌ها. Image فقط وقتی انتخاب شده پر است.</summary>
public sealed record HeroSlideSaveRequest(
    int? Id,
    string? Title,
    string? Subtitle,
    string? LinkUrl,
    IReadOnlyCollection<int>? AgeGroupIds,
    bool IsActive,
    Stream? Image,
    string? ImageFileName);
