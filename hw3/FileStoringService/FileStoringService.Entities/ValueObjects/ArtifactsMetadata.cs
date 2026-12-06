namespace FileStoringService.Entity.ValueObjects;

public sealed record ArtifactMetadata(
    Guid Id,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    DateTime CreatedAtUtc);