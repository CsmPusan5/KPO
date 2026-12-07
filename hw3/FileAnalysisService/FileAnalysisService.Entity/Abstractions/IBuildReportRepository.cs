using FileAnalysisService.Entity.Models;

namespace FileAnalysisService.Entity.Abstractions;

public interface IBuildReportRepository
{
    Task<BuildReport?> GetByIdAsync(Guid id, CancellationToken ct = default);

    // Все отчёты по заданию.
    // Упорядочены по <c>CreatedAtUtc</c>.
    Task<IReadOnlyList<BuildReport>> GetByAssignmentAsync(
        Guid assignmentId, CancellationToken ct = default);

    // Отчёт конкретной сдачи.
    Task<BuildReport?> GetBySubmissionAsync(
        Guid submissionId, CancellationToken ct = default);

    Task AddAsync(BuildReport report, CancellationToken ct = default);
}