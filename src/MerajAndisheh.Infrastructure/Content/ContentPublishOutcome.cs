using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>
/// نتیجه‌ی تلاش برای انتشار. اگر شرط‌های انتشار (بخش ۳.۳) کامل نباشد Errors همه‌ی شرط‌های ناقص را می‌گوید؛
/// Error فقط برای «پیدا نشد» یا «وضعیت نامناسب» است.
/// </summary>
public sealed record ContentPublishOutcome(bool Succeeded, ContentSaveError? Error, IReadOnlyList<PublishError> Errors)
{
    public static ContentPublishOutcome Published { get; } = new(true, null, []);

    public static ContentPublishOutcome Fail(ContentSaveError error) => new(false, error, []);

    public static ContentPublishOutcome Incomplete(IReadOnlyList<PublishError> errors) => new(false, null, errors);
}
