namespace FileAnalysisService.UseCases.Dtos;

/// <summary>
/// Запрос на анализ сдачи. OriginalFileName и FileSizeBytes Analysis берёт
/// из ответа Store при скачивании артефакта.
/// </summary>
public sealed record AnalyzeSubmissionCommand(
    Guid SubmissionId,
    Guid ArtifactId,
    Guid AssignmentId,
    string StudentId,
    string StudentName);