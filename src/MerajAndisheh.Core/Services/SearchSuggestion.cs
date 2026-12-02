namespace MerajAndisheh.Core.Services;

public enum SuggestionKind
{
    Content = 0,
    Topic = 1,
    Person = 2
}

/// <summary>یک پیشنهاد جستجوی زنده. Key: برای محتوا slug، برای موضوع و شخصیت شناسه‌ی عددی (متن).</summary>
public sealed record SearchSuggestion(SuggestionKind Kind, string Title, string Key);
