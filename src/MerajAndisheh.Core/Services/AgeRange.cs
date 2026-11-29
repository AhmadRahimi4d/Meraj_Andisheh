namespace MerajAndisheh.Core.Services;

/// <summary>بازه‌ی سنی یک رده (MaxAge خالی یعنی بدون سقف).</summary>
public sealed record AgeRange(int Id, int MinAge, int? MaxAge);
