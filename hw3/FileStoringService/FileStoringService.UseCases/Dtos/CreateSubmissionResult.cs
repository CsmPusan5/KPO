namespace FileStoringService.UseCases.Dtos;

public sealed record CreateSubmissionResult(
    Guid SubmissionId,
    Guid ArtifactId,
    DateTime SubmittedAtUtc);