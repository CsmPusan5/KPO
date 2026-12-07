using FileStoringService.UseCases.Assignments;
using FileStoringService.UseCases.Dtos;
using FileStoringService.UseCases.Submissions;
using Microsoft.AspNetCore.Mvc;

namespace FileStoringService.Web.Controllers;

[ApiController]
[Route("assignments")]
[Produces("application/json")]
public sealed class AssignmentsController : ControllerBase
{
    private readonly CreateAssignmentUseCase _create;
    private readonly ListAssignmentsUseCase _list;
    private readonly GetSubmissionsByAssignmentUseCase _getSubmissions;

    public AssignmentsController(
        CreateAssignmentUseCase create,
        ListAssignmentsUseCase list,
        GetSubmissionsByAssignmentUseCase getSubmissions)
    {
        _create = create;
        _list = list;
        _getSubmissions = getSubmissions;
    }

    [HttpPost]
    [ProducesResponseType(typeof(AssignmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AssignmentDto>> Create(
        [FromBody] CreateAssignmentRequest body, CancellationToken ct)
    {
        var dto = await _create.ExecuteAsync(
            new CreateAssignmentCommand(body.Code, body.Title), ct);
        return CreatedAtAction(nameof(List), value: dto);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AssignmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AssignmentDto>>> List(CancellationToken ct)
    {
        var dtos = await _list.ExecuteAsync(ct);
        return Ok(dtos);
    }

    /// <summary>
    /// Сводка сдач по заданию. Gateway дополнит её отчётами из Analysis
    /// и вернёт клиенту склейку «Submission + BuildReport».
    /// </summary>
    [HttpGet("{id:guid}/submissions")]
    [ProducesResponseType(typeof(IReadOnlyList<SubmissionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<SubmissionDto>>> GetSubmissions(
        Guid id, CancellationToken ct)
    {
        var dtos = await _getSubmissions.ExecuteAsync(id, ct);
        return Ok(dtos);
    }
}

public sealed record CreateAssignmentRequest(string Code, string Title);