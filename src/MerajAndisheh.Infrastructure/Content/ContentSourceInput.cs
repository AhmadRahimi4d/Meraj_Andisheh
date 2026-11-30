namespace MerajAndisheh.Infrastructure.Content;

/// <summary>یک منبع (عنوان الزامی، نشانی و توضیح اختیاری). ردیفِ کاملاً خالی نادیده گرفته می‌شود.</summary>
public sealed record ContentSourceInput(string? Title, string? Url, string? Note);
