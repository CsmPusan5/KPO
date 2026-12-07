namespace Gateway.Entity.Dtos.Analysis;

// Ответ Analysis: build-отчёт одной сдачи.
public sealed record AnalysisReportDto(
    Guid Id,
    Guid SubmissionId,
    Guid ArtifactId,
    Guid AssignmentId,
    string StudentId,
    string StudentName,
    string OriginalFileName,
    long FileSizeBytes,
    bool IsSuccessful,
    IReadOnlyList<AnalysisCheckDto> Checks,
    string AnalyzerVersion,
    TimeSpan Duration,
    DateTime CreatedAtUtc);