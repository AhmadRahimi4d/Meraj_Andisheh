namespace MerajAndisheh.Core.Services;

/// <summary>جابه‌جایی یک مورد در فهرست مرتب (اسلایدر، قفسه‌ها، صفحه‌های ثابت): یک جا بالا یا پایین.</summary>
public static class ReorderRules
{
    /// <summary>
    /// جهت از فرم: «up» ← -1 و «down» ← 1؛ هر چیز دیگر 0 (بی‌اثر).
    /// عدد منفی عمداً در فرم نمی‌رود: در فرهنگ فارسی علامت منفی با «-» ساده یکی نیست و تبدیل «-1» به عدد شکست می‌خورد.
    /// </summary>
    public static int ParseDirection(string? direction)
        => string.Equals(direction?.Trim(), "up", StringComparison.OrdinalIgnoreCase) ? -1
         : string.Equals(direction?.Trim(), "down", StringComparison.OrdinalIgnoreCase) ? 1
         : 0;

    /// <summary>
    /// ترتیب تازه‌ی شناسه‌ها پس از جابه‌جایی. direction منفی ← یک جا بالاتر، مثبت ← یک جا پایین‌تر.
    /// اگر شناسه نباشد یا جابه‌جایی ممکن نباشد (اولی که بالا برود یا آخری که پایین برود) null برمی‌گردد.
    /// مثال: [1,2,3] و برداشتن ۲ به بالا ← [2,1,3].
    /// </summary>
    public static IReadOnlyList<int>? Move(IReadOnlyList<int> orderedIds, int id, int direction)
    {
        var list = orderedIds.ToList();
        var index = list.IndexOf(id);
        if (index < 0 || direction == 0) return null;

        var target = direction < 0 ? index - 1 : index + 1;
        if (target < 0 || target >= list.Count) return null;

        (list[index], list[target]) = (list[target], list[index]);
        return list;
    }
}
