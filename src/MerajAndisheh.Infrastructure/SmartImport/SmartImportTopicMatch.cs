namespace MerajAndisheh.Infrastructure.SmartImport;

/// <summary>
/// تطبیق یک مسیر موضوع با درخت سایت. اگر TopicId پر باشد، موضوع موجود است. وگرنه «پیشنهاد ساخت»: ExistingParentId آخرین
/// والدِ موجودِ مسیر است (خالی یعنی از ریشه) و MissingSegments نام‌هایی که باید ساخته شوند، به ترتیب.
/// </summary>
public sealed record SmartImportTopicMatch(
    int Index,
    IReadOnlyList<string> Path,
    int? TopicId,
    int? ExistingParentId,
    IReadOnlyList<string> MissingSegments)
{
    public bool Exists => TopicId is not null;
}
