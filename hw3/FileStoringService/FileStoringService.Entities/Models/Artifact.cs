using FileStoringService.Entity.ValueObjects;

namespace FileStoringService.Entity.Models;

public sealed class Artifact
{
    public Guid Id { get; private set; }
    public FileName OriginalFileName { get; private set; } = null!;
    public ContentType ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public StorageKey StoragePath { get; private set; } = null!;
    public Sha256Hash Sha256 { get; private set; } = null!;
    public DateTime CreatedAtUtc { get; private set; }

    private Artifact() { }

    public Artifact(
        FileName originalFileName,
        ContentType contentType,
        long sizeBytes,
        StorageKey storagePath,
        Sha256Hash sha256)
    {
        Id = Guid.NewGuid();
        OriginalFileName = originalFileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        StoragePath = storagePath;
        Sha256 = sha256;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public ArtifactMetadata ToMetadata() => new(
        Id,
        OriginalFileName.Value,
        ContentType.Value,
        SizeBytes,
        Sha256.Value,
        CreatedAtUtc);
}