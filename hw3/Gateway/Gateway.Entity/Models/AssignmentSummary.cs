namespace Gateway.Entity.Models;

/// <summary>
/// Сводка по заданию для преподавателя.
/// <see cref="AnalysisAvailable"/> = false, если Analysis недоступен.
/// </summary>
public sealed record AssignmentSummary(
    Guid AssignmentId,
    IReadOnlyList<SubmissionSummary> Submissions,
    bool AnalysisAvailable,
    string? AnalysisError = null)
{
    public int TotalCount => Submissions.Count;
    public int PassedCount => Submissions.Count(s => s.IsSuccessful == true);
    public int FailedCount => Submissions.Count(s => s.IsSuccessful == false);
}