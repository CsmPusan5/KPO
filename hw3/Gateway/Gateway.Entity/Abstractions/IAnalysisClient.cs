using Gateway.Entity.Dtos.Analysis;

namespace Gateway.Entity.Abstractions;

public interface IAnalysisClient
{
    Task<AnalysisReportDto> AnalyzeAsync(
        Guid submissionId,
        Guid artifactId,
        Guid assignmentId,
        string studentId,
        string studentName,
        CancellationToken ct = default);

    Task<AnalysisReportDto> GetReportAsync(
        Guid reportId, CancellationToken ct = default);

    Task<IReadOnlyList<AnalysisReportDto>> GetReportsByAssignmentAsync(
        Guid assignmentId, CancellationToken ct = default);
}