namespace MerajAndisheh.Core.Services;

/// <summary>
/// طرح نمایش یک محتوا: کدام پخش‌کننده و با کدام فایل.
/// File: فایلی که پخش می‌شود (برای Video، Audio، Image، Pdf).
/// InfoFile: فایل اصلیِ کارت اطلاعات (برای FileInfo، و کنار پیش‌نمایش PDF پاورپوینت).
/// EmbedUrl: نشانی تعبیه (فقط Embed). ExternalUrl: نشانی منبع خارجی (Embed و ExternalLink).
/// </summary>
public sealed record PlayerPlan(
    PlayerKind Kind,
    ContentFileView? File = null,
    ContentFileView? InfoFile = null,
    string? EmbedUrl = null,
    string? ExternalUrl = null)
{
    public static PlayerPlan None { get; } = new(PlayerKind.None);

    /// <summary>آیا پخش‌کننده از /stream فایل می‌گیرد؟</summary>
    public bool UsesStream => Kind is PlayerKind.Video or PlayerKind.Audio or PlayerKind.Image or PlayerKind.Pdf;
}
