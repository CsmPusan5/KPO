using Gateway.Entity.Dtos.Analysis;
using Gateway.UseCases.Reports;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Web.Controllers;

[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public sealed class ReportsController : ControllerBase
{
    private readonly GetReportUseCase _get;

    public ReportsController(GetReportUseCase get) => _get = get;

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AnalysisReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<AnalysisReportDto>> Get(Guid id, CancellationToken ct)
    {
        var report = await _get.ExecuteAsync(id, ct);
        return Ok(report);
    }
}