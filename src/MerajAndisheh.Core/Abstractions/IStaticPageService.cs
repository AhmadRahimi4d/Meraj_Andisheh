using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>صفحه‌های ثابت برای بخش عمومی (مرحله‌ی ۱۸): لینک‌های فوتر و نمایش /p/{slug}.</summary>
public interface IStaticPageService
{
    /// <summary>صفحه‌هایی که ShowInFooter دارند، به ترتیب SortOrder.</summary>
    Task<IReadOnlyList<StaticPageLink>> GetFooterLinksAsync(CancellationToken cancellationToken = default);

    /// <summary>صفحه با نشانی داده‌شده (حروف بزرگ و کوچک فرقی ندارد)، یا null.</summary>
    Task<StaticPageView?> GetBySlugAsync(string? slug, CancellationToken cancellationToken = default);
}
