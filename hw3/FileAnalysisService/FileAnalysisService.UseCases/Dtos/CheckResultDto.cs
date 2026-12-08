using FileAnalysisService.Entity.ValueObjects;

namespace FileAnalysisService.UseCases.Dtos;

public sealed record CheckResultDto(
    string Code,
    string Outcome,
    string Message,
    string? Detail)
{
    public static CheckResultDto From(CheckResult c) =>
        new(c.Code.ToString(), c.Outcome.ToString(), c.Message, c.Detail);
}