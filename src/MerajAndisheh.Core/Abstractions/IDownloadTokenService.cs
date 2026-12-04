using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>لینک موقت و امضاشده‌ی دانلود: ۵ دقیقه، مخصوص یک کاربر و یک فایل (بخش ۳.۶ و ۷.۳).</summary>
public interface IDownloadTokenService
{
    string Create(int userId, int fileId);

    DownloadTokenCheck Validate(string? token, int? currentUserId);
}
