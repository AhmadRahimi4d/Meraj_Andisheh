using System.Security.Cryptography;
using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using Microsoft.AspNetCore.DataProtection;

namespace MerajAndisheh.Infrastructure.Downloads;

/// <summary>
/// توکن امضاشده و رمزنگاری‌شده‌ی دانلود با Data Protection خود ASP.NET Core، بدون کتابخانه‌ی اضافه (بخش ۷.۳).
/// مقدار توکن دست‌کاری‌شدنی نیست؛ زمان انقضا از IClock سنجیده می‌شود (نه ساعت داخلی کتابخانه) تا تست‌پذیر باشد.
/// هر خطای رمزگشایی (توکن خراب، کلید قدیمی، ناقص) یعنی «نامعتبر».
/// </summary>
public sealed class DownloadTokenService(IDataProtectionProvider provider, IClock clock) : IDownloadTokenService
{
    private readonly IDataProtector _protector = provider.CreateProtector("MerajAndisheh.Download.v1");

    public string Create(int userId, int fileId)
        => _protector.Protect(DownloadTokenRules.Serialize(DownloadTokenRules.Create(userId, fileId, clock.UtcNow)));

    public DownloadTokenCheck Validate(string? token, int? currentUserId)
    {
        if (string.IsNullOrWhiteSpace(token)) return new DownloadTokenCheck(DownloadTokenStatus.Invalid);

        string text;
        try
        {
            text = _protector.Unprotect(token);
        }
        catch (CryptographicException)
        {
            return new DownloadTokenCheck(DownloadTokenStatus.Invalid);
        }
        catch (FormatException)
        {
            return new DownloadTokenCheck(DownloadTokenStatus.Invalid);
        }

        return DownloadTokenRules.TryParse(text, out var payload)
            ? DownloadTokenRules.Evaluate(payload, currentUserId, clock.UtcNow)
            : new DownloadTokenCheck(DownloadTokenStatus.Invalid);
    }
}
