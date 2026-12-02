using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>جستجو و فیلتر محتوای منتشرشده برای بانک محتوا و پیشنهاد زنده (مرحله‌ی ۱۲).</summary>
public interface IContentSearchService
{
    /// <summary>
    /// یک صفحه از نتیجه. فقط محتوای منتشرشده و مجاز برای رده‌ی سنی (۳.۲) برمی‌گردد.
    /// شماره‌ی صفحه‌ی خارج از محدوده به آخرین صفحه برمی‌گردد.
    /// </summary>
    Task<PagedResult<ContentCardRow>> SearchAsync(
        ContentSearchCriteria criteria,
        AgeGroupOption ageGroup,
        TopicTree topics,
        CancellationToken cancellationToken = default);

    Task<ContentFilterOptions> GetFilterOptionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SearchSuggestion>> SuggestAsync(
        string? query,
        AgeGroupOption ageGroup,
        TopicTree topics,
        CancellationToken cancellationToken = default);
}
