using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>
/// درخت موضوعات فعال برای هر درخواست سایت (مگامنو در هر صفحه لازم است). کوتاه‌مدت در حافظه نگه داشته می‌شود
/// و با هر ویرایش موضوع در پنل <see cref="Invalidate"/> صدا زده می‌شود.
/// </summary>
public interface ITopicCatalog
{
    Task<TopicTree> GetTreeAsync(CancellationToken cancellationToken = default);

    void Invalidate();
}
