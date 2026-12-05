namespace MerajAndisheh.Core.Abstractions;

/// <summary>
/// وضعیت روشن/خاموش ماژول‌های اختیاری (FeatureKeys) برای اجبار در صفحه‌ها و منو (بخش ۵.۳):
/// ماژول خاموش ← نشانی‌هایش ۴۰۴، لینک منو و بخش پنل پنهان. ردیف ناموجود یعنی خاموش.
/// </summary>
public interface IFeatureGate
{
    Task<bool> IsEnabledAsync(string key, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<string>> GetEnabledAsync(CancellationToken cancellationToken = default);
}
