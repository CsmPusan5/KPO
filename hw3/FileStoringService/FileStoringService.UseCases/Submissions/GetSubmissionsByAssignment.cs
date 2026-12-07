using FileStoringService.Entity.Abstractions;
using FileStoringService.Entity.Exceptions;
using FileStoringService.Entity.Models;
using FileStoringService.UseCases.Dtos;

namespace FileStoringService.UseCases.Submissions;

public sealed class GetSubmissionsByAssignmentUseCase
{
    private readonly IAssignmentRepository _assignments;
    private readonly ISubmissionRepository _submissions;
    private readonly IArtifactRepository _artifacts;

    public GetSubmissionsByAssignmentUseCase(
        IAssignmentRepository assignments,
        ISubmissionRepository submissions,
        IArtifactRepository artifacts)
    {
        _assignments = assignments;
        _submissions = submissions;
        _artifacts = artifacts;
    }

    public async Task<IReadOnlyList<SubmissionDto>> ExecuteAsync(
        Guid assignmentId, CancellationToken ct)
    {
        // Задание должно существовать — иначе 404.
        if (await _assignments.GetByIdAsync(assignmentId, ct) is null)
            throw new EntityNotFoundException(nameof(Assignment), assignmentId);

        var submissions = await _submissions.GetByAssignmentAsync(assignmentId, ct);
        if (submissions.Count == 0)
            return Array.Empty<SubmissionDto>();

        // Один запрос за всеми артефактами — избегаем N+1.
        var artifacts = await _artifacts.GetByIdsAsync(
            submissions.Select(s => s.ArtifactId), ct);
        var byId = artifacts.ToDictionary(a => a.Id);

        return submissions
            .Select(s =>
            {
                var art = byId[s.ArtifactId]; // инвариант: Submission ссылается на существующий Artifact
                return new SubmissionDto(
                    s.Id,
                    s.AssignmentId,
                    s.ArtifactId,
                    s.StudentId.Value,
                    s.StudentName.Value,
                    s.SubmittedAtUtc,
                    art.OriginalFileName.Value,
                    art.SizeBytes);
            })
            .ToList();
    }
}