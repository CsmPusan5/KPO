namespace Gateway.Entity.Dtos.Analysis;

// Один чек из build-отчёта Analysis.
public sealed record AnalysisCheckDto(
    string Code,
    string Outcome,
    string Message,
    string? Detail);