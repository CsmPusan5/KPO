namespace Gateway.Entity.Dtos.Store;

/// <summary>
/// Ответ Store: сдача. Денормализованные OriginalFileName/SizeBytes
/// приходят из Store, чтобы Gateway не делал второй запрос за артефактом.
/// </summary>
public sealed record StoreSubmissionDto(
    Guid SubmissionId,
    Guid AssignmentId,
    Guid ArtifactId,
    string StudentId,
    string StudentName,
    DateTime SubmittedAtUtc,
    string OriginalFileName,
    long SizeBytes);