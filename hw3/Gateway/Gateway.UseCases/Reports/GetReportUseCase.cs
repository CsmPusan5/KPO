using Gateway.Entity.Abstractions;
using Gateway.Entity.Dtos.Analysis;

namespace Gateway.UseCases.Reports;

public sealed class GetReportUseCase
{
    private readonly IAnalysisClient _analysis;

    public GetReportUseCase(IAnalysisClient analysis) => _analysis = analysis;

    public Task<AnalysisReportDto> ExecuteAsync(Guid reportId, CancellationToken ct) =>
        _analysis.GetReportAsync(reportId, ct);
}