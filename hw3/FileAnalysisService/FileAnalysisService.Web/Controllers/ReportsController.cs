using FileAnalysisService.UseCases.Dtos;
using FileAnalysisService.UseCases.Reports;
using Microsoft.AspNetCore.Mvc;

namespace FileAnalysisService.Web.Controllers;

[ApiController]
[Route("reports")]
[Produces("application/json")]
public sealed class ReportsController : ControllerBase
{
    private readonly GetReportUseCase _get;

    public ReportsController(GetReportUseCase get) => _get = get;

    /// <summary>Получить отчёт по идентификатору.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BuildReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BuildReportDto>> Get(Guid id, CancellationToken ct)
    {
        var dto = await _get.ExecuteAsync(id, ct);
        return Ok(dto);
    }
}

[ApiController]
[Route("assignments")]
[Produces("application/json")]
public sealed class AssignmentReportsController : ControllerBase
{
    private readonly GetReportsByAssignmentUseCase _get;

    public AssignmentReportsController(GetReportsByAssignmentUseCase get) => _get = get;

    [HttpGet("{id:guid}/reports")]
    [ProducesResponseType(typeof(IReadOnlyList<BuildReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BuildReportDto>>> GetByAssignment(
        Guid id, CancellationToken ct)
    {
        var dtos = await _get.ExecuteAsync(id, ct);
        return Ok(dtos);
    }
}