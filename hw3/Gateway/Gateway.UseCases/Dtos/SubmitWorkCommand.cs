namespace Gateway.UseCases.Dtos;

/// <summary>
/// Команда "сдать работу". Gateway проксирует файл в Store и метаданные -
/// в Store и Analysis. Валидация - на стороне Store.
/// </summary>
public sealed record SubmitWorkCommand(
    Stream File,
    string FileName,
    string? ContentType,
    Guid AssignmentId,
    string StudentId,
    string StudentName);