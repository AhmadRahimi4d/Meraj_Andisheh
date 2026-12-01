namespace MerajAndisheh.Infrastructure.SmartImport;

/// <summary>تطبیق یک نام (برچسب یا شخصیت) با سایت: Id پر یعنی موجود است؛ وگرنه «پیشنهاد ساخت».</summary>
public sealed record SmartImportNameMatch(int Index, string Name, int? Id)
{
    public bool Exists => Id is not null;
}
