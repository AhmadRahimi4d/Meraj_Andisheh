namespace MerajAndisheh.Core.Domain.Enums;

/// <summary>نوع رویداد دانلود (بخش ۶.۵ سند). فایل = دانلود فایل محتوا (مرحله‌ی ۱۴)؛ استوری = ساخت استوری (مرحله‌ی ۲۵).</summary>
public enum DownloadKind : byte
{
    File = 1,
    Story = 2
}
