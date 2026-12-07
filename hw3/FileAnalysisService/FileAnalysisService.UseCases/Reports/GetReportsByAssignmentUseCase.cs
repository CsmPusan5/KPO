using FileAnalysisService.Entity.Abstractions;
using FileAnalysisService.Entity.Models;
using FileAnalysisService.UseCases.Dtos;

namespace FileAnalysisService.UseCases.Reports;

public sealed class GetReportsByAssignmentUseCase
{
    private readonly IBuildReportRepository _reports;

    public GetReportsByAssignmentUseCase(IBuildReportRepository reports) => _reports = reports;

    public async Task<IReadOnlyList<BuildReportDto>> ExecuteAsync(
        Guid assignmentId, CancellationToken ct)
    {
        var reports = await _reports.GetByAssignmentAsync(assignmentId, ct);
        return [.. reports.Select(BuildReportDto.From)];
    }
}