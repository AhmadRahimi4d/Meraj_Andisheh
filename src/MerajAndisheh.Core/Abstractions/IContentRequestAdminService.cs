using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>مدیریت درخواست‌ها در پنل (کلید requests.manage): فهرست، تغییر وضعیت، یادداشت و لینک به محتوا.</summary>
public interface IContentRequestAdminService
{
    /// <summary>فهرست با فیلتر وضعیت (null = همه) و جستجو در عنوان. ثبت‌شده‌ها قدیمی‌ترین اول (نوبتی)، بقیه جدیدترین اول.</summary>
    Task<PagedResult<ContentRequestAdminRow>> GetListAsync(ContentRequestStatus? status, string? query, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>تعداد درخواست‌های «ثبت‌شده» (نشان فهرست).</summary>
    Task<int> CountSubmittedAsync(CancellationToken cancellationToken = default);

    Task<ContentRequestAdminDetail?> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>ذخیره‌ی وضعیت و یادداشت. اگر وضعیت از «انجام‌شده» خارج شود، لینک محتوا برداشته می‌شود.</summary>
    Task<ContentRequestUpdateResult> UpdateAsync(int id, ContentRequestStatus status, string? note, CancellationToken cancellationToken = default);

    /// <summary>لینک به محتوای منتشرشده؛ فقط برای درخواست «انجام‌شده».</summary>
    Task<ContentRequestLinkResult> LinkContentAsync(int id, int contentId, CancellationToken cancellationToken = default);

    Task<bool> UnlinkContentAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>جستجوی محتوای منتشرشده (عنوان یا متن نرمال‌شده) برای انتخاب لینک؛ حداکثر take مورد.</summary>
    Task<IReadOnlyList<ContentLinkCandidate>> SearchPublishedContentAsync(string? query, int take, CancellationToken cancellationToken = default);
}
