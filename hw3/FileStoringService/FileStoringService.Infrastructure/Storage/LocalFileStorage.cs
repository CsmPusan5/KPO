using System.Security.Cryptography;
using FileStoringService.Entity.Exceptions;
using FileStoringService.Entity.ValueObjects;
using FileStoringService.Infrastructure.Storage;
using FileStoringService.UseCases.Abstractions;
using FileStoringService.UseCases.Exceptions;
using Microsoft.Extensions.Options;

namespace FileStoringService.Infrastructure.Storage;

internal sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<LocalFileStorageOptions> options)
    {
        _root = Path.GetFullPath(options.Value.RootPath);
        Directory.CreateDirectory(_root);
    }

    public async Task<StoredFile> SaveAsync(
        Stream content, long maxBytes, CancellationToken ct = default)
    {
        var key = BuildKey();
        var fullPath = Resolve(key);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        long size = 0;
        try
        {
            await using var file = new FileStream(
                fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 64 * 1024, useAsync: true);

            using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[64 * 1024];

            int read;
            while ((read = await content.ReadAsync(buffer.AsMemory(), ct)) > 0)
            {
                size += read;
                if (size > maxBytes)
                    throw new StorageLimitExceededException(maxBytes);

                hasher.AppendData(buffer, 0, read);
                await file.WriteAsync(buffer.AsMemory(0, read), ct);
            }

            await file.FlushAsync(ct);

            var sha256 = Convert.ToHexString(hasher.GetHashAndReset()).ToLowerInvariant();
            return new StoredFile(key, Sha256Hash.Create(sha256), size);
        }
        catch
        {
            // любой сбой (лимит, I/O, отмена) — файл удаляется.
            TryDelete(fullPath);
            throw;
        }
    }

    public async Task<Stream> OpenReadAsync(string? key, CancellationToken ct = default)
    {
        if (key is null) 
            throw new DomainException("Key must not be null");
        var fullPath = Resolve(key);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Artifact blob '{key}' not found.", fullPath);

        // FileShare.Read — параллельные скачивания разрешены.
        return new FileStream(
            fullPath, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 64 * 1024, useAsync: true);
    }

    public Task DeleteAsync(string? key, CancellationToken ct = default)
    {
        if (key is null) return Task.CompletedTask;
        TryDelete(Resolve(key));
        return Task.CompletedTask;
    }

    // ----- helpers -----

    private static string BuildKey()
    {
        var now = DateTime.UtcNow;
        // {yyyy}/{MM}/{dd}/{guid:N} — без расширения: MIME хранится в Artifact.ContentType.
        return $"{now:yyyy}/{now:MM}/{now:dd}/{Guid.NewGuid():N}";
    }

    private string Resolve(string key)
    {
        // Дополнительная защита: VO уже отсекает ".." и ведущий '/',
        // но проверим ещё раз, что итоговый путь лежит внутри корня.
        var full = Path.GetFullPath(Path.Combine(_root, key));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal) &&
            full != _root)
        {
            throw new InvalidOperationException($"Storage key escapes root: '{key}'.");
        }
        return full;
    }

    private static void TryDelete(string fullPath)
    {
        try { if (File.Exists(fullPath)) File.Delete(fullPath); }
        catch { /* компенсация не должна маскировать исходную ошибку */ }
    }
}