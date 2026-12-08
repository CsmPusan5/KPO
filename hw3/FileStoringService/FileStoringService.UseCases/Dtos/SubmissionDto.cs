namespace FileStoringService.UseCases.Dtos;

public sealed record SubmissionDto(
    Guid SubmissionId,
    Guid AssignmentId,
    Guid ArtifactId,
    string StudentId,
    string StudentName,
    DateTime SubmittedAtUtc,
    string OriginalFileName,
    long SizeBytes);