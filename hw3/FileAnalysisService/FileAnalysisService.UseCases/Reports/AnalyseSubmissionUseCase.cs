using FileAnalysisService.Entity.Abstractions;
using FileAnalysisService.Entity.Models;
using FileAnalysisService.UseCases.Abstractions;
using FileAnalysisService.UseCases.Dtos;

namespace FileAnalysisService.UseCases.Reports;

public sealed class AnalyzeSubmissionUseCase
{
    private readonly IBuildReportRepository _reports;
    private readonly IUnitOfWork _uow;
    private readonly IFileAnalyzer _analyzer;
    private readonly IArtifactFetcher _fetcher;

    public AnalyzeSubmissionUseCase(
        IBuildReportRepository reports,
        IUnitOfWork uow,
        IFileAnalyzer analyzer,
        IArtifactFetcher fetcher)
    {
        _reports = reports;
        _uow = uow;
        _analyzer = analyzer;
        _fetcher = fetcher;
    }

    public async Task<BuildReportDto> ExecuteAsync(
        AnalyzeSubmissionCommand cmd, CancellationToken ct)
    {
        // Идемпотентность: повторный вызов на тот же SubmissionId возвращает готовый.
        var existing = await _reports.GetBySubmissionAsync(cmd.SubmissionId, ct);
        if (existing is not null)
            return BuildReportDto.From(existing);

        // Скачать артефакт из Store.
        //    Если Store недоступен или артефакта нет — ArtifactUnavailableException,
        await using var artifact = await _fetcher.FetchAsync(cmd.ArtifactId, ct);

        var (checks, duration) = await _analyzer.AnalyzeAsync(
            artifact.Content, artifact.SizeBytes, artifact.OriginalFileName, ct);

        // Собрать агрегат и сохранить.
        var report = BuildReport.Create(
            submissionId: cmd.SubmissionId,
            artifactId: cmd.ArtifactId,
            assignmentId: cmd.AssignmentId,
            studentId: cmd.StudentId,
            studentName: cmd.StudentName,
            originalFileName: artifact.OriginalFileName,
            fileSizeBytes: artifact.SizeBytes,
            checks: checks,
            duration: duration,
            analyzerVersion: _analyzer.Version);

        await _reports.AddAsync(report, ct);
        await _uow.SaveChangesAsync(ct);

        return BuildReportDto.From(report);
    }
}