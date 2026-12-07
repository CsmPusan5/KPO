using FileStoringService.Entity.Models;

namespace FileStoringService.Entity.Abstractions;

public interface IArtifactRepository
{
    Task<Artifact?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Artifact artifact, CancellationToken ct = default);
    Task<IReadOnlyList<Artifact>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
}