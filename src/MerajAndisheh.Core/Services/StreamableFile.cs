namespace MerajAndisheh.Core.Services;

/// <summary>فایلی که اجازه‌ی خدمت‌رسانی از /stream دارد (کلید ذخیره‌سازی + نوع MIME از روی پسوند).</summary>
public sealed record StreamableFile(string StorageKey, string MimeType);
