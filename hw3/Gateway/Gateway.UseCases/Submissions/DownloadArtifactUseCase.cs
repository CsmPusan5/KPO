using Gateway.Entity.Abstractions;
using Gateway.Entity.Dtos.Store;

namespace Gateway.UseCases.Submissions;

public sealed class DownloadArtifactUseCase
{
    private readonly IStoreClient _store;

    public DownloadArtifactUseCase(IStoreClient store) => _store = store;

    public Task<StoreArtifactStream> ExecuteAsync(Guid artifactId, CancellationToken ct) =>
        _store.DownloadArtifactAsync(artifactId, ct);
}