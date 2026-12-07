namespace FileStoringService.UseCases.Dtos;

/// <summary>
/// Команда «принять сдачу»: файл + метаданные.
/// Поток <see cref="Content"/> принадлежит вызывающему (Web-слой dispose'ит).
/// </summary>
public sealed record CreateSubmissionCommand(
    Stream Content,
    string OriginalFileName,
    string? ContentType,
    Guid AssignmentId,
    string StudentId,
    string StudentName);