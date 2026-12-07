using FileStoringService.Entity.Models;

namespace FileStoringService.Entity.Abstractions;

public interface ISubmissionRepository
{
    Task<Submission?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Submission>> GetByAssignmentAsync(Guid assignmentId, CancellationToken ct = default);
    Task AddAsync(Submission submission, CancellationToken ct = default);
}