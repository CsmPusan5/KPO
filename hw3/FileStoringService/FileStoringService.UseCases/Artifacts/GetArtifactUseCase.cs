using FileStoringService.Entity.Abstractions;
using FileStoringService.Entity.Exceptions;
using FileStoringService.Entity.Models;
using FileStoringService.UseCases.Abstractions;
using FileStoringService.UseCases.Dtos;

namespace FileStoringService.UseCases.Artifacts;

public sealed class GetArtifactUseCase
{
    private readonly IArtifactRepository _artifacts;
    private readonly IFileStorage _storage;

    public GetArtifactUseCase(IArtifactRepository artifacts, IFileStorage storage)
    {
        _artifacts = artifacts;
        _storage = storage;
    }

    public async Task<ArtifactDownload> ExecuteAsync(Guid artifactId, CancellationToken ct)
    {
        var artifact = await _artifacts.GetByIdAsync(artifactId, ct)
            ?? throw new EntityNotFoundException(nameof(Artifact), artifactId);

        var stream = await _storage.OpenReadAsync(artifact.StoragePath, ct);
        return new ArtifactDownload(artifact.ToMetadata(), stream);
    }
}