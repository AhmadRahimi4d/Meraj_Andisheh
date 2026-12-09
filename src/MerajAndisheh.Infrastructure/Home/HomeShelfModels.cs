using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Infrastructure.Home;

/// <summary>یک قفسه در فهرست پنل. TopicName فقط برای نوع ByTopic پر است.</summary>
public sealed record HomeShelfRow(int Id, string Title, HomeShelfType Type, int? TopicId, string? TopicName, int SortOrder, bool IsVisible);

/// <summary>درخواست ذخیره‌ی قفسه. Id خالی = قفسه‌ی جدید. TopicId فقط برای ByTopic می‌ماند.</summary>
public sealed record HomeShelfSaveRequest(int? Id, string? Title, HomeShelfType Type, int? TopicId, bool IsVisible);
