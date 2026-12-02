using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Web.AgeGate;

/// <summary>وضعیت رده‌ی سنی درخواست جاری: رده‌های فعال، رده‌ی مؤثر، و اینکه کاربر انتخاب کرده یا نه.</summary>
public sealed record AgeContext(IReadOnlyList<AgeGroupOption> Groups, AgeGroupOption? Current, bool HasChosen)
{
    /// <summary>دروازه‌ی سن وقتی نمایش داده می‌شود که کاربر انتخاب نکرده و رده‌ای برای انتخاب وجود دارد.</summary>
    public bool ShowGate => !HasChosen && Groups.Count > 0;
}
