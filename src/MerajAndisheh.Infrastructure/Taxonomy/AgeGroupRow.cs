namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>یک رده‌ی سنی (Key ثابت است: child، teen، youth، adult).</summary>
public sealed record AgeGroupRow(int Id, string Key, string Name, int MinAge, int? MaxAge, string ThemeKey, int SortOrder, bool IsActive);
