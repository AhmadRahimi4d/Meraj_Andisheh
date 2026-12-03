using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// تعیین پخش‌کننده‌ی یک محتوا از روی فایل‌هایش (جدول ۳.۵ و تصمیم‌های مرحله‌ی ۱۳). منطق خالص.
/// ۱) اولین «فایل اصلی» (به ترتیب SortOrder و Id) تعیین‌کننده است.
/// ۲) فایل خارجی: آپارات ← تعبیه؛ هر نشانی معتبر دیگر ← دکمه‌ی «مشاهده در منبع».
/// ۳) فایل آپلودشده: نوع از روی پسوند؛ اگر پخش‌پذیر نبود (مثلاً pptx) و فایل «پیش‌نمایش» PDF هم دارد،
///    همان PDF با نمایشگر PDF نشان داده می‌شود و کارت اطلاعات فایل اصلی هم می‌ماند.
/// فایل‌های «پیوست» فعلاً نمایش داده نمی‌شوند (دانلود در مرحله‌ی ۱۴).
/// </summary>
public static class ContentPlayerPlanner
{
    public static PlayerPlan Plan(IReadOnlyList<ContentFileView> files)
    {
        var main = files
            .Where(f => f.Kind == FileKind.Main)
            .OrderBy(f => f.SortOrder).ThenBy(f => f.Id)
            .FirstOrDefault();

        if (main is null) return PlayerPlan.None;

        if (main.StorageType == StorageType.External)
        {
            if (!ExternalLinkRules.TryNormalize(main.ExternalUrl, out var url)) return PlayerPlan.None;

            return AparatEmbedRules.TryBuildEmbedUrl(url, out var embed)
                ? new PlayerPlan(PlayerKind.Embed, EmbedUrl: embed, ExternalUrl: url)
                : new PlayerPlan(PlayerKind.ExternalLink, ExternalUrl: url);
        }

        var kind = MediaPlayerRules.KindFor(main.Extension);
        if (MediaPlayerRules.IsStreamable(main.Extension)) return new PlayerPlan(kind, File: main);

        var preview = files
            .Where(f => f.Kind == FileKind.Preview && f.StorageType != StorageType.External && f.Extension == "pdf")
            .OrderBy(f => f.SortOrder).ThenBy(f => f.Id)
            .FirstOrDefault();

        return preview is not null
            ? new PlayerPlan(PlayerKind.Pdf, File: preview, InfoFile: main)
            : new PlayerPlan(PlayerKind.FileInfo, InfoFile: main);
    }
}
