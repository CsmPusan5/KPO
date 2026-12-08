namespace FileStoringService.UseCases.Dtos;

/// <summary>
/// Команда "принять сдачу": файл + метаданные.
/// </summary>
public sealed record CreateSubmissionCommand(
    Stream Content,
    string OriginalFileName,
    string? ContentType,
    Guid AssignmentId,
    string StudentId,
    string StudentName);