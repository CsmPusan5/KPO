using FileStoringService.Entity.ValueObjects;
using FileStoringService.UseCases.Dtos;
using FileStoringService.UseCases.Submissions;
using Microsoft.AspNetCore.Mvc;

namespace FileStoringService.Web.Controllers;

[ApiController]
[Route("submissions")]
[Produces("application/json")]
public sealed class SubmissionsController : ControllerBase
{
    private readonly CreateSubmissionUseCase _create;
    private readonly GetSubmissionUseCase _get;

    public SubmissionsController(
        CreateSubmissionUseCase create, GetSubmissionUseCase get)
    {
        _create = create;
        _get = get;
    }

    /// <summary>Принять сдачу: файл + метаданные студента и задания.</summary>
    [HttpPost]
    [RequestSizeLimit(FileSize.MaxBytes + (1L << 20))]
    [RequestFormLimits(MultipartBodyLengthLimit = FileSize.MaxBytes + (1L << 20))]
    [ProducesResponseType(typeof(CreateSubmissionResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<CreateSubmissionResult>> Create(
        [FromForm] CreateSubmissionForm form, CancellationToken ct)
    {
        await using var content = form.File.OpenReadStream();

        var cmd = new CreateSubmissionCommand(
            Content: content,
            OriginalFileName: form.File.FileName,
            ContentType: form.File.ContentType,
            AssignmentId: form.AssignmentId,
            StudentId: form.StudentId,
            StudentName: form.StudentName);

        var result = await _create.ExecuteAsync(cmd, ct);

        return CreatedAtAction(
            actionName: nameof(Get),
            routeValues: new { id = result.SubmissionId },
            value: result);
    }

    /// <summary>Получить сдачу по идентификатору.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SubmissionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubmissionDto>> Get(Guid id, CancellationToken ct)
    {
        var dto = await _get.ExecuteAsync(id, ct);
        return Ok(dto);
    }
}

/// <summary>Форма multipart для POST /submissions.</summary>
public sealed class CreateSubmissionForm
{
    [FromForm(Name = "file")]
    public IFormFile File { get; set; } = default!;

    [FromForm(Name = "assignment_id")]
    public Guid AssignmentId { get; set; }

    [FromForm(Name = "student_id")]
    public string StudentId { get; set; } = "";

    [FromForm(Name = "student_name")]
    public string StudentName { get; set; } = "";
}