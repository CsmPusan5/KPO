using FileStoringService.Entity.Abstractions;
using FileStoringService.Entity.Models;
using FileStoringService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FileStoringService.Infrastructure.Persistence.Repositories;

internal sealed class ArtifactRepository : IArtifactRepository
{
    private readonly FileStoringDbContext _db;
    public ArtifactRepository(FileStoringDbContext db) => _db = db;

    public Task<Artifact?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Artifacts.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Artifact>> GetByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        var set = ids.Distinct().ToArray();
        if (set.Length == 0) return Array.Empty<Artifact>();

        return await _db.Artifacts
            .Where(a => set.Contains(a.Id))
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task AddAsync(Artifact artifact, CancellationToken ct = default) =>
        await _db.Artifacts.AddAsync(artifact, ct);
}