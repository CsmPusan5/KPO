using FileStoringService.Entity.ValueObjects;

namespace FileStoringService.UseCases.Dtos;

public sealed record ArtifactDownload(
    ArtifactMetadata Metadata,
    Stream Content) : IAsyncDisposable
{
    public ValueTask DisposeAsync() => Content.DisposeAsync();
}