using Gateway.Entity.Models;
using Gateway.UseCases.Dtos;
using Gateway.UseCases.Submissions;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Web.Controllers;

[ApiController]
[Route("api/submissions")]
[Produces("application/json")]
public sealed class SubmissionsController : ControllerBase
{
    private readonly SubmitWorkUseCase _submit;
    private readonly GetSubmissionDetailsUseCase _get;

    public SubmissionsController(
        SubmitWorkUseCase submit, GetSubmissionDetailsUseCase get)
    {
        _submit = submit;
        _get = get;
    }

    /// <summary>
    /// Сдать работу: сохранить файл в Store -> запустить анализ в Analysis ->
    /// вернуть склеенный результат. Синхронно: ответ содержит и submissionId,
    /// и build-отчёт (если Analysis доступен).
    /// </summary>
    [HttpPost]
    [RequestSizeLimit(100L << 20)]
    [RequestFormLimits(MultipartBodyLengthLimit = 100L << 20)]
    [ProducesResponseType(typeof(SubmitWorkResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(SubmitWorkResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<SubmitWorkResult>> Submit(
        [FromForm] SubmitWorkForm form, CancellationToken ct)
    {
        await using var content = form.File.OpenReadStream();

        var cmd = new SubmitWorkCommand(
            File: content,
            FileName: form.File.FileName,
            ContentType: form.File.ContentType,
            AssignmentId: form.AssignmentId,
            StudentId: form.StudentId,
            StudentName: form.StudentName);

        var result = await _submit.ExecuteAsync(cmd, ct);

        return CreatedAtAction(
            actionName: nameof(Get),
            routeValues: new { id = result.SubmissionId },
            value: result);
    }

    /// <summary>
    /// Детали сдачи: Store-метаданные + Analysis-отчёт (если есть).
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SubmissionSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<SubmissionSummary>> Get(Guid id, CancellationToken ct)
    {
        var summary = await _get.ExecuteAsync(id, ct);
        return Ok(summary);
    }
}

// Multipart-форма для POST /api/submissions.
public sealed class SubmitWorkForm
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