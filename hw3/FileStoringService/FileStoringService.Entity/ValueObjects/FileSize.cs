// Entity/ValueObjects/FileSize.cs
using FileStoringService.Entity.Exceptions;

namespace FileStoringService.Entity.ValueObjects;

public sealed record FileSize
{
    public const long MaxBytes = 100L << 20;

    public long Bytes { get; }
    internal FileSize(long bytes) => Bytes = bytes;

    public static FileSize Create(long bytes)
    {
        if (bytes <= 0)
            throw new DomainException("File is empty or has negative size.");
        if (bytes > MaxBytes)
            throw new DomainException($"File size {bytes} exceeds limit {MaxBytes}.");
        return new FileSize(bytes);
    }
}