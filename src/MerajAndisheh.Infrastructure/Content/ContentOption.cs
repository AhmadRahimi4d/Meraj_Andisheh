namespace MerajAndisheh.Infrastructure.Content;

/// <summary>یک گزینه‌ی انتخابی فرم محتوا (موضوع با عمق درخت، برچسب، شخصیت، سطح اثرگذاری یا رده‌ی سنی).</summary>
public sealed record ContentOption(int Id, string Name, int Depth = 0, bool IsActive = true);
