using FileAnalysisService.Entity.Abstractions;
using FileAnalysisService.Entity.Exceptions;
using FileAnalysisService.Entity.Models;
using FileAnalysisService.UseCases.Dtos;

namespace FileAnalysisService.UseCases.Reports;

public sealed class GetReportUseCase
{
    private readonly IBuildReportRepository _reports;

    public GetReportUseCase(IBuildReportRepository reports) => _reports = reports;

    public async Task<BuildReportDto> ExecuteAsync(Guid reportId, CancellationToken ct)
    {
        var report = await _reports.GetByIdAsync(reportId, ct)
            ?? throw new EntityNotFoundException(nameof(BuildReport), reportId);

        return BuildReportDto.From(report);
    }
}