namespace MerajAndisheh.Core.Services;

/// <summary>
/// قواعد بازه‌ی سنی رده‌ها (بخش ۳.۱): هر بازه معتبر باشد و با بازه‌ی هیچ رده‌ی دیگری هم‌پوشانی نداشته باشد.
/// «بدون سقف» فقط برای رده‌ای ممکن است که هیچ رده‌ی دیگری بالاتر از آن شروع نشود (همان هم‌پوشانی است).
/// منطق خالص.
/// </summary>
public static class AgeRangeRules
{
    public const int AbsoluteMinAge = 1;
    public const int AbsoluteMaxAge = 120;

    /// <summary>
    /// بازه‌ی [minAge، maxAge] را برای رده‌ی candidateId با بقیه‌ی رده‌ها می‌سنجد.
    /// null یعنی درست است؛ در غیر این صورت AgeMinInvalid، AgeMaxInvalid یا AgeOverlap.
    /// </summary>
    public static TaxonomyError? Validate(int candidateId, int minAge, int? maxAge, IEnumerable<AgeRange> allRanges)
    {
        if (minAge < AbsoluteMinAge || minAge > AbsoluteMaxAge) return TaxonomyError.AgeMinInvalid;

        if (maxAge is not null && (maxAge < minAge || maxAge > AbsoluteMaxAge)) return TaxonomyError.AgeMaxInvalid;

        var candidateMax = maxAge ?? int.MaxValue;

        foreach (var other in allRanges)
        {
            if (other.Id == candidateId) continue;

            var otherMax = other.MaxAge ?? int.MaxValue;
            if (minAge <= otherMax && other.MinAge <= candidateMax) return TaxonomyError.AgeOverlap;
        }

        return null;
    }
}
