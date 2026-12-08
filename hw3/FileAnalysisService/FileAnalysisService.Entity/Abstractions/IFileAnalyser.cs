using FileAnalysisService.Entity.ValueObjects;

public interface IFileAnalyzer
{
    Task<(IReadOnlyList<CheckResult> Checks, TimeSpan Duration)> AnalyzeAsync(
        Stream content, long sizeBytes, string originalFileName,
        CancellationToken ct = default);

    string Version { get; }
}