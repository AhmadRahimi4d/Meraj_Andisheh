using MerajAndisheh.Core.Domain;

namespace MerajAndisheh.Core.Services;

/// <summary>رده‌ی خنثی (مثل بزرگسال، بدون فیلتر سخت) برای وقتی که هیچ رده‌ی فعالی در دیتابیس نیست.</summary>
public static class AgeGroupDefaults
{
    public static AgeGroupOption Neutral { get; } = new(0, AgeGroupKeys.Adult, string.Empty, 0, null, ThemeCatalog.Default, 0);
}
