namespace MerajAndisheh.Core.Services;

/// <summary>قواعد پیشنهاد زنده (بخش ۳.۷): از ۲ نویسه، حداکثر ۸ پیشنهاد از عنوان محتوا، موضوع و شخصیت.</summary>
public static class SuggestionRules
{
    public const int MinChars = 2;
    public const int MaxItems = 8;
    public const int MaxTopics = 2;
    public const int MaxPeople = 2;

    /// <summary>آیا عبارت (پس از نرمال‌سازی) دست‌کم ۲ نویسه دارد؟</summary>
    public static bool IsLongEnough(string? query)
        => SearchTextNormalizer.Normalize(query).Replace(" ", string.Empty).Length >= MinChars;

    /// <summary>
    /// ترکیب پیشنهادها: حداکثر ۲ موضوع و ۲ شخصیت؛ بقیه‌ی جاها تا سقف ۸ را عنوان محتوا پر می‌کند.
    /// ترتیب نمایش: موضوع‌ها، شخصیت‌ها، محتواها.
    /// </summary>
    public static IReadOnlyList<SearchSuggestion> Mix(
        IEnumerable<SearchSuggestion> topics,
        IEnumerable<SearchSuggestion> people,
        IEnumerable<SearchSuggestion> contents)
    {
        var topicList = topics.Take(MaxTopics).ToList();
        var peopleList = people.Take(MaxPeople).ToList();
        var contentList = contents.Take(Math.Max(0, MaxItems - topicList.Count - peopleList.Count)).ToList();

        return topicList.Concat(peopleList).Concat(contentList).ToList();
    }
}
