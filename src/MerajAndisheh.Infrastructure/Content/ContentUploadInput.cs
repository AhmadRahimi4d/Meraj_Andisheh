namespace MerajAndisheh.Infrastructure.Content;

/// <summary>فایل آپلودشده‌ی یک درخواست (جریان باید Seek داشته باشد؛ جریان IFormFile همین‌طور است).</summary>
public sealed record ContentUploadInput(Stream Stream, string? FileName);
