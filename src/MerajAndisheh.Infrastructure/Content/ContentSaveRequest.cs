using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>
/// ذخیره‌ی پیش‌نویس محتوا (ساخت با Id خالی، ویرایش با Id). همه‌ی تب‌های فرم در یک درخواست می‌آید.
/// فایل‌ها: RemoveFileIds فایل‌های موجود را برمی‌دارد، FileSettings پرچم دانلود را عوض می‌کند، و NewFile / ExternalUrl
/// حداکثر یک فایل و یک لینک تازه اضافه می‌کنند (فایل اصلی و پیش‌نمایش هرکدام یکی است و جایگزین قبلی می‌شود).
/// Thumbnail اگر پر باشد، تصویر شاخص قبلی را عوض می‌کند.
/// </summary>
public sealed record ContentSaveRequest(
    int? Id,
    string? Title,
    string? Summary,
    ContentFormat? Format,
    string? Body,
    int? ImpactLevelId,
    int? ReadWatchMinutes,
    bool IsFeatured,
    ContentUploadInput? Thumbnail,
    IReadOnlyList<ContentSourceInput> Sources,
    IReadOnlyList<int> TopicIds,
    IReadOnlyList<int> TagIds,
    IReadOnlyList<int> PersonIds,
    IReadOnlyList<int> AgeGroupIds,
    IReadOnlyList<ContentFileSetting> FileSettings,
    IReadOnlyList<int> RemoveFileIds,
    ContentUploadInput? NewFile,
    FileKind NewFileKind,
    string? ExternalUrl,
    FileKind ExternalKind);
