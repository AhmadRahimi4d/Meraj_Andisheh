namespace MerajAndisheh.Core.Services;

/// <summary>
/// بررسی امضای واقعی فایل (magic bytes): محتوا باید با پسوند بخواند. مثلاً exe که پسوندش pdf شده رد می‌شود.
/// فقط ۱۶ بایت اول لازم است. فایل‌های Office جدید (docx، xlsx، pptx) و zip همگی با «PK» شروع می‌شوند
/// و از روی ۱۶ بایت اول از هم جدا نمی‌شوند؛ فایل‌های قدیمی doc و ppt با امضای OLE2 شروع می‌شوند.
/// </summary>
public static class FileSignatureChecker
{
    /// <summary>تعداد بایت اولی که برای تشخیص لازم است.</summary>
    public const int HeaderLength = 16;

    public static bool Matches(string extension, ReadOnlySpan<byte> header)
    {
        return extension switch
        {
            "png" => StartsWith(header, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A),
            "jpg" or "jpeg" => StartsWith(header, 0xFF, 0xD8, 0xFF),
            "webp" => StartsWith(header, 0x52, 0x49, 0x46, 0x46) && At(header, 8, 0x57, 0x45, 0x42, 0x50), // RIFF....WEBP
            "pdf" => StartsWith(header, 0x25, 0x50, 0x44, 0x46, 0x2D), // %PDF-
            "mp4" or "m4a" => At(header, 4, 0x66, 0x74, 0x79, 0x70), // ....ftyp
            "webm" => StartsWith(header, 0x1A, 0x45, 0xDF, 0xA3),
            "mp3" => StartsWith(header, 0x49, 0x44, 0x33) || IsMpegFrame(header), // ID3 یا فریم MPEG
            "ogg" => StartsWith(header, 0x4F, 0x67, 0x67, 0x53), // OggS
            "zip" or "docx" or "xlsx" or "pptx" =>
                StartsWith(header, 0x50, 0x4B, 0x03, 0x04) || StartsWith(header, 0x50, 0x4B, 0x05, 0x06),
            "doc" or "ppt" => StartsWith(header, 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1),
            _ => false
        };
    }

    private static bool IsMpegFrame(ReadOnlySpan<byte> header)
        => header.Length >= 2 && header[0] == 0xFF && (header[1] & 0xE0) == 0xE0;

    private static bool StartsWith(ReadOnlySpan<byte> header, params byte[] signature) => At(header, 0, signature);

    private static bool At(ReadOnlySpan<byte> header, int offset, params byte[] signature)
    {
        if (header.Length < offset + signature.Length) return false;
        return header.Slice(offset, signature.Length).SequenceEqual(signature);
    }
}
