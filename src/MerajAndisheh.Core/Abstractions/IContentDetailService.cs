using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>صفحه‌ی جزئیات محتوا و فایل‌های قابل پخش (مرحله‌ی ۱۳).</summary>
public interface IContentDetailService
{
    /// <summary>
    /// محتوای منتشرشده‌ی مجاز برای رده‌ی سنی (۳.۲) با نشانی داده‌شده؛ در غیر این صورت null (صفحه ۴۰۴ می‌دهد).
    /// پیش‌نویس، بایگانی‌شده، ناموجود و غیرمجاز برای کودک همه null‌اند.
    /// </summary>
    Task<ContentDetail?> GetBySlugAsync(string? slug, AgeGroupOption ageGroup, CancellationToken cancellationToken = default);

    /// <summary>
    /// محتوای مرتبط: منتشرشده و مجاز برای رده‌ی سنی، با حداقل یک موضوع مشترک، به ترتیب «تعداد موضوع مشترک» و بعد جدیدتر.
    /// خود محتوا نمی‌آید. اگر موردی نباشد فهرست خالی است (بخش پنهان می‌شود).
    /// </summary>
    Task<IReadOnlyList<ContentCardRow>> GetRelatedAsync(
        int contentId, IReadOnlyCollection<int> topicIds, AgeGroupOption ageGroup, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// فایلی که /stream/{fileId} اجازه‌ی خدمت‌رسانی‌اش را دارد، یا null (۴۰۴).
    /// شرط‌ها: فایل اصلی یا پیش‌نمایش؛ غیرخارجی؛ کلید ذخیره‌سازی معتبر؛ پسوند پخش‌پذیر (ویدیو، صوت، تصویر، PDF)؛
    /// و محتوای آن منتشرشده و مجاز برای رده‌ی سنی باشد.
    /// </summary>
    Task<StreamableFile?> FindStreamableFileAsync(int fileId, AgeGroupOption ageGroup, CancellationToken cancellationToken = default);
}
