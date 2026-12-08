using FileAnalysisService.UseCases.Dtos;
using FileAnalysisService.UseCases.Reports;
using Microsoft.AspNetCore.Mvc;

namespace FileAnalysisService.Web.Controllers;

[ApiController]
[Route("analyses")]
[Produces("application/json")]
public sealed class AnalysesController : ControllerBase
{
    private readonly AnalyzeSubmissionUseCase _analyze;

    public AnalysesController(AnalyzeSubmissionUseCase analyze) => _analyze = analyze;

    /// <summary>
    /// Проанализировать сдачу. Идемпотентно по SubmissionId:
    /// повторный вызов вернёт уже существующий отчёт без повторного анализа.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(BuildReportDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(BuildReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<BuildReportDto>> Analyze(
        [FromBody] AnalyzeSubmissionRequest body, CancellationToken ct)
    {
        var cmd = new AnalyzeSubmissionCommand(
            SubmissionId: body.SubmissionId,
            ArtifactId: body.ArtifactId,
            AssignmentId: body.AssignmentId,
            StudentId: body.StudentId,
            StudentName: body.StudentName);

        var dto = await _analyze.ExecuteAsync(cmd, ct);

        return CreatedAtAction(
            actionName: nameof(ReportsController.Get),
            controllerName: "Reports",
            routeValues: new { id = dto.Id },
            value: dto);
    }
}

public sealed record AnalyzeSubmissionRequest(
    Guid SubmissionId,
    Guid ArtifactId,
    Guid AssignmentId,
    string StudentId,
    string StudentName);