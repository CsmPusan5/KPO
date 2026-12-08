using Gateway.Entity.Abstractions;
using Gateway.Entity.Dtos.Analysis;
using Gateway.Entity.Exceptions;
using Gateway.Entity.Models;

namespace Gateway.UseCases.Submissions;

public sealed class GetSubmissionDetailsUseCase
{
    private readonly IStoreClient _store;
    private readonly IAnalysisClient _analysis;

    public GetSubmissionDetailsUseCase(IStoreClient store, IAnalysisClient analysis)
    {
        _store = store;
        _analysis = analysis;
    }

    public async Task<SubmissionSummary> ExecuteAsync(Guid submissionId, CancellationToken ct)
    {
        var submission = await _store.GetSubmissionAsync(submissionId, ct);

        AnalysisReportDto? report = null;
        try
        {
            var reports = await _analysis.GetReportsByAssignmentAsync(submission.AssignmentId, ct);
            report = reports.FirstOrDefault(r => r.SubmissionId == submissionId);
        }
        catch (Exception ex) when (ex is DownstreamUnavailableException or DownstreamNotFoundException)
        {
            return SubmissionSummary.From(submission);
        }

        return SubmissionSummary.From(submission, report);
    }
}