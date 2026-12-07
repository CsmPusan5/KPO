using FileStoringService.Entity.Abstractions;
using FileStoringService.Entity.Models;
using FileStoringService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FileStoringService.Infrastructure.Persistence.Repositories;

internal sealed class SubmissionRepository : ISubmissionRepository
{
    private readonly FileStoringDbContext _db;
    public SubmissionRepository(FileStoringDbContext db) => _db = db;

    public Task<Submission?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Submissions.FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<Submission>> GetByAssignmentAsync(
        Guid assignmentId, CancellationToken ct = default)
    {
        return await _db.Submissions
            .Where(s => s.AssignmentId == assignmentId)
            .OrderBy(s => s.SubmittedAtUtc)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task AddAsync(Submission submission, CancellationToken ct = default) =>
        await _db.Submissions.AddAsync(submission, ct);
}