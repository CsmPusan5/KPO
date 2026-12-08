using Gateway.Entity.Abstractions;
using Gateway.Entity.Dtos.Analysis;
using Gateway.Entity.Exceptions;
using Gateway.UseCases.Dtos;

namespace Gateway.UseCases.Submissions;

public sealed class SubmitWorkUseCase
{
    private readonly IStoreClient _store;
    private readonly IAnalysisClient _analysis;

    public SubmitWorkUseCase(IStoreClient store, IAnalysisClient analysis)
    {
        _store = store;
        _analysis = analysis;
    }

    public async Task<SubmitWorkResult> ExecuteAsync(
        SubmitWorkCommand cmd, CancellationToken ct)
    {
        var submission = await _store.CreateSubmissionAsync(
            cmd.File, cmd.FileName, cmd.ContentType,
            cmd.AssignmentId, cmd.StudentId, cmd.StudentName, ct);

        AnalysisReportDto? report = null;
        string? analysisError = null;
        try
        {
            report = await _analysis.AnalyzeAsync(
                submission.SubmissionId, submission.ArtifactId,
                cmd.AssignmentId, cmd.StudentId, cmd.StudentName, ct);
        }
        catch (Exception ex) when (ex is DownstreamUnavailableException or DownstreamNotFoundException)
        {
            analysisError = ex.Message;
        }

        return new SubmitWorkResult(
            SubmissionId: submission.SubmissionId,
            ArtifactId: submission.ArtifactId,
            ReportId: report?.Id,
            IsSuccessful: report?.IsSuccessful,
            Checks: report?.Checks,
            AnalysisError: analysisError);
    }
}