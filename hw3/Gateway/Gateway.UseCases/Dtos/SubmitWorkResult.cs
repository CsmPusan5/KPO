using Gateway.Entity.Dtos.Analysis;

namespace Gateway.UseCases.Dtos;

/// <summary>
/// Результат сдачи. <see cref="IsSuccessful"/> = null, если Store сохранил,
/// но Analysis упал: сдача валидна, отчёта нет.
/// </summary>
public sealed record SubmitWorkResult(
    Guid SubmissionId,
    Guid ArtifactId,
    Guid? ReportId,
    bool? IsSuccessful,
    IReadOnlyList<AnalysisCheckDto>? Checks,
    string? AnalysisError);