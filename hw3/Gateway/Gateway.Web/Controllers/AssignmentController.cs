using Gateway.Entity.Dtos.Store;
using Gateway.Entity.Models;
using Gateway.UseCases.Assignments;
using Gateway.UseCases.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Web.Controllers;

[ApiController]
[Route("api/assignments")]
[Produces("application/json")]
public sealed class AssignmentsController : ControllerBase
{
    private readonly CreateAssignmentUseCase _create;
    private readonly GetAssignmentSummaryUseCase _summary;

    public AssignmentsController(
        CreateAssignmentUseCase create,
        GetAssignmentSummaryUseCase summary)
    {
        _create = create;
        _summary = summary;
    }

    [HttpPost]
    [ProducesResponseType(typeof(StoreAssignmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<StoreAssignmentDto>> Create(
        [FromBody] CreateAssignmentRequest body, CancellationToken ct)
    {
        var dto = await _create.ExecuteAsync(
            new CreateAssignmentCommand(body.Code, body.Title), ct);
        return CreatedAtAction(nameof(GetSummary), new { id = dto.Id }, dto);
    }

    /// <summary>
    /// Сводка по заданию для преподавателя.
    /// Store и Analysis опрашиваются параллельно
    /// </summary>
    [HttpGet("{id:guid}/summary")]
    [ProducesResponseType(typeof(AssignmentSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<AssignmentSummary>> GetSummary(
        Guid id, CancellationToken ct)
    {
        var summary = await _summary.ExecuteAsync(id, ct);
        return Ok(summary);
    }
}

public sealed record CreateAssignmentRequest(string Code, string Title);