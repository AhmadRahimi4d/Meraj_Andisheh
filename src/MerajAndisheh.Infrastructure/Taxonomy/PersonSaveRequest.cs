namespace MerajAndisheh.Infrastructure.Taxonomy;

/// <summary>
/// ساخت (Id خالی) یا ویرایش شخصیت. Photo اگر پر باشد عکس جدید است (جریان باید Seek داشته باشد) و جای عکس قبلی را می‌گیرد؛
/// RemovePhoto عکس فعلی را برمی‌دارد (وقتی عکس جدید نیامده باشد).
/// </summary>
public sealed record PersonSaveRequest(
    int? Id,
    string? Name,
    string? Bio,
    Stream? Photo,
    string? PhotoFileName,
    bool RemovePhoto);
