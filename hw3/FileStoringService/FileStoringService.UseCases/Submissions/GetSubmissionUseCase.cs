using FileStoringService.Entity.Abstractions;
using FileStoringService.Entity.Exceptions;
using FileStoringService.Entity.Models;
using FileStoringService.UseCases.Dtos;

namespace FileStoringService.UseCases.Submissions;

public sealed class GetSubmissionUseCase
{
    private readonly ISubmissionRepository _submissions;
    private readonly IArtifactRepository _artifacts;

    public GetSubmissionUseCase(
        ISubmissionRepository submissions, IArtifactRepository artifacts)
    {
        _submissions = submissions;
        _artifacts = artifacts;
    }

    public async Task<SubmissionDto> ExecuteAsync(Guid submissionId, CancellationToken ct)
    {
        var submission = await _submissions.GetByIdAsync(submissionId, ct)
            ?? throw new EntityNotFoundException(nameof(Submission), submissionId);

        var artifact = await _artifacts.GetByIdAsync(submission.ArtifactId, ct)
            ?? throw new EntityNotFoundException(nameof(Artifact), submission.ArtifactId);

        return new SubmissionDto(
            submission.Id,
            submission.AssignmentId,
            submission.ArtifactId,
            submission.StudentId.Value,
            submission.StudentName.Value,
            submission.SubmittedAtUtc,
            artifact.OriginalFileName.Value,
            artifact.SizeBytes);
    }
}