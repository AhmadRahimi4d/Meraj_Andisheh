using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Microsoft.Extensions.Options;

namespace MerajAndisheh.Infrastructure.Storage;

/// <summary>
/// ذخیره‌سازی فایل روی دیسک سرور (بخش ۷.۲). مرحله‌ی ۲۸ پیاده‌سازی S3 را کنار آن می‌گذارد.
/// نام فایل روی دیسک GUID تصادفی است؛ ساختار: {RootPath}/{files|public}/{سال}/{ماه}/{guid}.{پسوند}.
/// هر کلید پیش از رسیدن به دیسک با StorageKeyRules بررسی می‌شود (جلوگیری از Path Traversal).
/// </summary>
public sealed class LocalFileStorage : IFileStorage
{
    private const int BufferSize = 81920;

    private readonly string _root;
    private readonly IClock _clock;

    public LocalFileStorage(IOptions<FileStorageOptions> options, IClock clock)
    {
        var rootPath = options.Value.RootPath;
        if (string.IsNullOrWhiteSpace(rootPath) || !Path.IsPathRooted(rootPath))
            throw new InvalidOperationException("Storage:RootPath must be an absolute path.");

        _root = Path.GetFullPath(rootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        _clock = clock;
    }

    public async Task<string> SaveAsync(Stream content, string originalName, string contentType,
        StorageArea area = StorageArea.Private, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        // فقط پسوند از نام اصلی گرفته می‌شود؛ خود نام هرگز به مسیر دیسک نمی‌رسد
        var extension = FileTypeRules.NormalizeExtension(originalName);
        if (extension is null || extension.Length > 10 || !extension.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9')))
            extension = "bin";

        var key = StorageKeyRules.Build(area, _clock.UtcNow, Guid.NewGuid(), extension);
        var path = ResolvePath(key);

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        try
        {
            await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);
            await content.CopyToAsync(target, BufferSize, cancellationToken);
        }
        catch
        {
            // فایل نیمه‌کاره نماند
            TryDelete(path);
            throw;
        }

        return key;
    }

    public Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(key);
        if (!File.Exists(path)) throw new FileNotFoundException("Stored file not found.", key);

        Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        File.Delete(ResolvePath(key)); // اگر فایل نباشد خطا نمی‌دهد
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        => Task.FromResult(File.Exists(ResolvePath(key)));

    /// <summary>کلید را به مسیر کامل دیسک تبدیل می‌کند؛ کلید نامعتبر یا خارج از ریشه ArgumentException می‌دهد.</summary>
    private string ResolvePath(string key)
    {
        if (!StorageKeyRules.IsValid(key))
            throw new ArgumentException("Invalid storage key.", nameof(key));

        var full = Path.GetFullPath(Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar)));

        // کمربند دوم: حتی با کلید معتبر، مسیر نهایی باید زیر ریشه بماند
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Invalid storage key.", nameof(key));

        return full;
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (IOException) { /* بی‌اهمیت: پاک‌سازی بهترین‌تلاش است */ }
        catch (UnauthorizedAccessException) { }
    }
}
