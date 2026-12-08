using FileAnalysisService.Entity.Exceptions;
using FileAnalysisService.Entity.ValueObjects;

namespace FileAnalysisService.Entity.Models;

/// <summary>
/// Отчёт о проверке собираемости одной сдачи.
/// Агрегат: содержит все чеки и итоговый вердикт.
/// </summary>
public sealed class BuildReport
{
    public Guid Id { get; private set; }

    // Внешние ссылки на Store
    public Guid SubmissionId { get; private set; }
    public Guid ArtifactId { get; private set; }
    public Guid AssignmentId { get; private set; }
    
    // Информация для преподователя
    public string StudentId { get; private set; } = null!;
    public string StudentName { get; private set; } = null!;
    public string OriginalFileName { get; private set; } = null!;
    public long FileSizeBytes { get; private set; }

    // Вердикт
    public bool IsSuccessful { get; private set; }

    // Проверки
    private readonly List<CheckResult> _checks = new();
    public IReadOnlyList<CheckResult> Checks => _checks;

    // Метаданные прогона
    public string AnalyzerVersion { get; private set; } = null!;
    public TimeSpan Duration { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private BuildReport() { }

    /// <summary>
    /// Единственный способ создать отчёт. Все инварианты проверяются здесь,
    /// IsSuccessful вычисляется из чеков — снаружи подменить нельзя.
    /// </summary>
    public static BuildReport Create(
        Guid submissionId,
        Guid artifactId,
        Guid assignmentId,
        string studentId,
        string studentName,
        string originalFileName,
        long fileSizeBytes,
        IReadOnlyList<CheckResult> checks,
        TimeSpan duration,
        string analyzerVersion)
    {
        if (submissionId == Guid.Empty)
            throw new DomainException("SubmissionId is required.");
        if (artifactId == Guid.Empty)
            throw new DomainException("ArtifactId is required.");
        if (assignmentId == Guid.Empty)
            throw new DomainException("AssignmentId is required.");
        if (string.IsNullOrWhiteSpace(studentId))
            throw new DomainException("StudentId is required.");
        if (string.IsNullOrWhiteSpace(studentName))
            throw new DomainException("StudentName is required.");
        if (string.IsNullOrWhiteSpace(originalFileName))
            throw new DomainException("OriginalFileName is required.");
        if (fileSizeBytes < 0)
            throw new DomainException("FileSizeBytes cannot be negative.");
        if (checks is null || checks.Count == 0)
            throw new DomainException("At least one check is required.");
        if (string.IsNullOrWhiteSpace(analyzerVersion))
            throw new DomainException("AnalyzerVersion is required.");

        var report = new BuildReport
        {
            Id = Guid.NewGuid(),
            SubmissionId = submissionId,
            ArtifactId = artifactId,
            AssignmentId = assignmentId,
            StudentId = studentId.Trim(),
            StudentName = studentName.Trim(),
            OriginalFileName = originalFileName.Trim(),
            FileSizeBytes = fileSizeBytes,
            AnalyzerVersion = analyzerVersion.Trim(),
            Duration = duration,
            CreatedAtUtc = DateTime.UtcNow
        };

        report._checks.AddRange(checks);
        report.IsSuccessful = !report._checks.Any(c => c.IsBlockingFailure);

        return report;
    }
}