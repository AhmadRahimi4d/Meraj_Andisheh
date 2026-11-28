namespace MerajAndisheh.Core.Domain.Enums;

/// <summary>
/// محل نگهداری فایل در لایه‌ی ذخیره‌سازی (بخش ۷.۲ سند).
/// خصوصی: فقط از طریق برنامه و با بررسی دسترسی داده می‌شود (دانلود امضاشده، پخش‌کننده).
/// عمومی: فقط تصاویر (مثل تصویر شاخص) که از نشانی عمومی /media خدمت‌رسانی می‌شوند.
/// </summary>
public enum StorageArea : byte
{
    Private = 1,
    Public = 2
}
