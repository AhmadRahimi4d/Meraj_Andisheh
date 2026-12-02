namespace MerajAndisheh.Web.AgeGate;

/// <summary>رده‌ی سنی مؤثر درخواست جاری (یک بار برای هر درخواست محاسبه می‌شود).</summary>
public interface IAgeContextAccessor
{
    Task<AgeContext> GetAsync(HttpContext httpContext);
}
