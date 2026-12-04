using System.Globalization;

namespace MerajAndisheh.Core.Services;

/// <summary>محتوای توکن دانلود: برای یک کاربر و یک فایل، تا زمان انقضا.</summary>
public sealed record DownloadTokenPayload(int UserId, int FileId, DateTime ExpiresAtUtc);

public enum DownloadTokenStatus
{
    Valid = 0,

    /// <summary>توکن دست‌کاری‌شده، ناقص یا ناشناخته است.</summary>
    Invalid = 1,

    /// <summary>توکن برای کاربر دیگری ساخته شده است.</summary>
    WrongUser = 2,

    /// <summary>مهلت ۵ دقیقه گذشته است.</summary>
    Expired = 3
}

/// <summary>نتیجه‌ی اعتبارسنجی توکن؛ FileId فقط وقتی Valid باشد معتبر است.</summary>
public sealed record DownloadTokenCheck(DownloadTokenStatus Status, int FileId = 0);

/// <summary>
/// قواعد خالص توکن دانلود (بخش ۳.۶ و ۷.۳): اعتبار ۵ دقیقه، مخصوص یک کاربر و یک فایل.
/// مثال سند: کاربر X ساعت ۱۰:۰۰ لینک می‌گیرد؛ ۱۰:۰۴ موفق، ۱۰:۰۶ «منقضی شده»، لینک X توسط Y رد.
/// امضا و رمزنگاری با Data Protection است (DownloadTokenService)؛ اینجا فقط قالب داده و تصمیم است.
/// </summary>
public static class DownloadTokenRules
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private const string Version = "v1";

    public static DownloadTokenPayload Create(int userId, int fileId, DateTime nowUtc)
        => new(userId, fileId, nowUtc + Lifetime);

    /// <summary>قالب متنی: v1|userId|fileId|زمان انقضا (ثانیه‌ی یونیکس).</summary>
    public static string Serialize(DownloadTokenPayload payload)
        => string.Join('|', Version,
            payload.UserId.ToString(CultureInfo.InvariantCulture),
            payload.FileId.ToString(CultureInfo.InvariantCulture),
            new DateTimeOffset(DateTime.SpecifyKind(payload.ExpiresAtUtc, DateTimeKind.Utc)).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));

    public static bool TryParse(string? text, out DownloadTokenPayload payload)
    {
        payload = null!;
        if (string.IsNullOrEmpty(text)) return false;

        var parts = text.Split('|');
        if (parts.Length != 4 || parts[0] != Version) return false;

        if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var userId) || userId <= 0) return false;
        if (!int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var fileId) || fileId <= 0) return false;
        if (!long.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var expires)) return false;

        try
        {
            payload = new DownloadTokenPayload(userId, fileId, DateTimeOffset.FromUnixTimeSeconds(expires).UtcDateTime);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    /// <summary>
    /// ترتیب بررسی: کاربر دیگر ← رد (حتی اگر منقضی هم باشد، چیزی درباره‌ی لینک دیگران لو نمی‌رود)؛
    /// بعد انقضا. درست در لحظه‌ی انقضا هنوز معتبر است.
    /// </summary>
    public static DownloadTokenCheck Evaluate(DownloadTokenPayload payload, int? currentUserId, DateTime nowUtc)
    {
        if (currentUserId is null || payload.UserId != currentUserId) return new DownloadTokenCheck(DownloadTokenStatus.WrongUser);
        if (nowUtc > payload.ExpiresAtUtc) return new DownloadTokenCheck(DownloadTokenStatus.Expired);

        return new DownloadTokenCheck(DownloadTokenStatus.Valid, payload.FileId);
    }
}
