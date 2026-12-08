using Gateway.Entity.Dtos.Analysis;

namespace Gateway.Entity.Models;

/// <summary>
/// Склейка Store + Analysis для одной сдачи.
/// Поля из Analysis опциональны: submission может быть без отчёта
/// </summary>
public sealed record SubmissionSummary(
    Guid SubmissionId,
    Guid AssignmentId,
    string StudentId,
    string StudentName,
    DateTime SubmittedAtUtc,
    string OriginalFileName,
    long SizeBytes,

    Guid? ReportId,
    bool? IsSuccessful,
    IReadOnlyList<AnalysisCheckDto>? Checks)
{
    public static SubmissionSummary From(
    Dtos.Store.StoreSubmissionDto submission,
    AnalysisReportDto? report = null) =>
    new(
        SubmissionId: submission.SubmissionId,
        AssignmentId: submission.AssignmentId,
        StudentId: submission.StudentId,
        StudentName: submission.StudentName,
        SubmittedAtUtc: submission.SubmittedAtUtc,
        OriginalFileName: submission.OriginalFileName,
        SizeBytes: submission.SizeBytes,
        ReportId: report?.Id,
        IsSuccessful: report?.IsSuccessful,
        Checks: report?.Checks);
    public bool HasReport => ReportId is not null;

    public bool IsFailed => IsSuccessful == false;

    public bool IsPassed => IsSuccessful == true;
}

