using FileAnalysisService.Entity.Models;

namespace FileAnalysisService.UseCases.Dtos;

public sealed record BuildReportDto(
    Guid Id,
    Guid SubmissionId,
    Guid ArtifactId,
    Guid AssignmentId,
    string StudentId,
    string StudentName,
    string OriginalFileName,
    long FileSizeBytes,
    bool IsSuccessful,
    IReadOnlyList<CheckResultDto> Checks,
    string AnalyzerVersion,
    TimeSpan Duration,
    DateTime CreatedAtUtc)
{
    public static BuildReportDto From(BuildReport r) => new(
        r.Id, r.SubmissionId, r.ArtifactId, r.AssignmentId,
        r.StudentId, r.StudentName, r.OriginalFileName, r.FileSizeBytes,
        r.IsSuccessful,
        r.Checks.Select(CheckResultDto.From).ToList(),
        r.AnalyzerVersion, r.Duration, r.CreatedAtUtc);
}