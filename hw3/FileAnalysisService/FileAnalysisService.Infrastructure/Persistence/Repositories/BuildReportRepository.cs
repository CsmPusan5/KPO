using FileAnalysisService.Entity.Abstractions;
using FileAnalysisService.Entity.Models;
using Microsoft.EntityFrameworkCore;


namespace FileAnalysisService.Infrastructure.Persistence.Repositories;

internal sealed class BuildReportRepository : IBuildReportRepository
{
    private readonly AnalysisDbContext _db;
    public BuildReportRepository(AnalysisDbContext db) => _db = db;

    public Task<BuildReport?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.BuildReports.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<BuildReport>> GetByAssignmentAsync(
        Guid assignmentId, CancellationToken ct = default)
    {
        return await _db.BuildReports
            .Where(r => r.AssignmentId == assignmentId)
            .OrderBy(r => r.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public Task<BuildReport?> GetBySubmissionAsync(
        Guid submissionId, CancellationToken ct = default) =>
        _db.BuildReports
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.SubmissionId == submissionId, ct);

    public async Task AddAsync(BuildReport report, CancellationToken ct = default) =>
        await _db.BuildReports.AddAsync(report, ct);
}