using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>سقف حجم آپلود به مگابایت (پیش‌فرض ۵۰۰ برای ویدیو و ۱۰۰ برای بقیه؛ بخش ۳.۴).</summary>
public sealed record UploadLimits(int MaxVideoMb, int MaxOtherMb)
{
    public const int DefaultMaxVideoMb = 500;
    public const int DefaultMaxOtherMb = 100;

    public static UploadLimits Default { get; } = new(DefaultMaxVideoMb, DefaultMaxOtherMb);

    public int MaxMbFor(UploadCategory category) => category == UploadCategory.Video ? MaxVideoMb : MaxOtherMb;

    public long MaxBytesFor(UploadCategory category) => MaxMbFor(category) * 1024L * 1024L;
}
