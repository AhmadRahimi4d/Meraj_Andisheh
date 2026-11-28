namespace MerajAndisheh.Core.Services;

/// <summary>نتیجه‌ی آپلود: یا File پر است یا Error (برای TooLarge، سقف مجاز به مگابایت در LimitMb).</summary>
public sealed record UploadResult(StoredFile? File, UploadError? Error, int? LimitMb = null)
{
    public bool Succeeded => File is not null;
}
