namespace MerajAndisheh.Core.Services;

/// <summary>یک منبع و مستند محتوا برای کادر «منبع و مستندات معتبر».</summary>
public sealed record ContentSourceView(string Title, string? Url, string? Note, int SortOrder);
