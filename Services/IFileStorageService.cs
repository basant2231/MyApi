namespace MyApi.Services;

/// <summary>
/// Storage backend abstraction for uploaded files.
/// Default is <see cref="LocalFileStorageService"/> (`App_Data/uploads/`).
/// Replace DI registration with S3 / Azure Blob adapter for multi-instance deployments.
/// </summary>
public interface IFileStorageService
{
    Task<string> SaveAsync(string fileName, Stream content, CancellationToken ct = default);
    Task<Stream?> OpenReadAsync(string storedKey, CancellationToken ct = default);
}

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _uploadRoot;

    public LocalFileStorageService(IHostEnvironment env)
    {
        _uploadRoot = Path.GetFullPath(Path.Combine(env.ContentRootPath, "App_Data", "uploads"));
        Directory.CreateDirectory(_uploadRoot);
    }

    public async Task<string> SaveAsync(string fileName, Stream content, CancellationToken ct = default)
    {
        var safeName = ValidateSafeKey(fileName);
        var destPath = ResolveSafePath(safeName);
        await using var fs = File.Create(destPath);
        await content.CopyToAsync(fs, ct);
        return safeName;
    }

    public Task<Stream?> OpenReadAsync(string storedKey, CancellationToken ct = default)
    {
        if (!TryValidateSafeKey(storedKey, out var safeName))
            return Task.FromResult<Stream?>(null);

        var fullPath = ResolveSafePath(safeName);
        if (!File.Exists(fullPath))
            return Task.FromResult<Stream?>(null);

        Stream stream = File.OpenRead(fullPath);
        return Task.FromResult<Stream?>(stream);
    }

    private string ResolveSafePath(string safeName)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_uploadRoot, safeName));
        if (!fullPath.StartsWith(_uploadRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Invalid storage path.");
        return fullPath;
    }

    private static string ValidateSafeKey(string key)
    {
        if (!TryValidateSafeKey(key, out var safeName))
            throw new InvalidOperationException("Invalid storage file name.");
        return safeName;
    }

    private static bool TryValidateSafeKey(string key, out string safeName)
    {
        safeName = string.Empty;
        if (string.IsNullOrWhiteSpace(key)) return false;
        if (key.Contains("..", StringComparison.Ordinal) || key.Contains('/') || key.Contains('\\')) return false;
        var fileName = Path.GetFileName(key);
        if (!string.Equals(fileName, key, StringComparison.Ordinal)) return false;
        safeName = fileName;
        return true;
    }
}
