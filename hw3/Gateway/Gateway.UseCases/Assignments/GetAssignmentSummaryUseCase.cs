using Gateway.Entity.Abstractions;
using Gateway.Entity.Dtos.Analysis;
using Gateway.Entity.Dtos.Store;
using Gateway.Entity.Exceptions;
using Gateway.Entity.Models;

namespace Gateway.UseCases.Assignments;

public sealed class GetAssignmentSummaryUseCase
{
    private readonly IStoreClient _store;
    private readonly IAnalysisClient _analysis;

    public GetAssignmentSummaryUseCase(IStoreClient store, IAnalysisClient analysis)
    {
        _store = store;
        _analysis = analysis;
    }

    public async Task<AssignmentSummary> ExecuteAsync(Guid assignmentId, CancellationToken ct)
    {
        var submissionsTask = _store.GetSubmissionsByAssignmentAsync(assignmentId, ct);
        var reportsTask     = _analysis.GetReportsByAssignmentAsync(assignmentId, ct);

        IReadOnlyList<StoreSubmissionDto> submissions;
        try
        {
            submissions = await submissionsTask;
        }
        catch
        {
            _ = reportsTask.ContinueWith(_ => { }, TaskScheduler.Default);
            throw;
        }

        IReadOnlyList<AnalysisReportDto> reports = Array.Empty<AnalysisReportDto>();
        string? analysisError = null;
        try
        {
            reports = await reportsTask;
        }
        catch (Exception ex) when (ex is DownstreamUnavailableException or DownstreamNotFoundException)
        {
            analysisError = ex.Message;
        }

        var reportsById = reports.ToDictionary(r => r.SubmissionId);
        var summaries = submissions
            .Select(s => SubmissionSummary.From(s, reportsById.GetValueOrDefault(s.SubmissionId)))
            .ToList();

        return new AssignmentSummary(
            AssignmentId: assignmentId,
            Submissions: summaries,
            AnalysisAvailable: analysisError is null,
            AnalysisError: analysisError);
    }
}