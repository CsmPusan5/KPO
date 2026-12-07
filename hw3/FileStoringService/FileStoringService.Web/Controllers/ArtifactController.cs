using FileStoringService.UseCases.Artifacts;
using Microsoft.AspNetCore.Mvc;

namespace FileStoringService.Web.Controllers;

[ApiController]
[Route("artifacts")]
public sealed class ArtifactsController : ControllerBase
{
    private readonly GetArtifactUseCase _get;

    public ArtifactsController(GetArtifactUseCase get) => _get = get;

    /// <summary>Скачать сохранённый артефакт по идентификатору.</summary>
    [HttpGet("{id:guid}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var download = await _get.ExecuteAsync(id, ct);
        try
        {
            // File() забирает поток во владение и Dispose'ит его после отправки.
            // Content-Disposition: attachment; filename=<оригинальное имя из БД>.
            return File(
                fileStream: download.Content,
                contentType: download.Metadata.ContentType,
                fileDownloadName: download.Metadata.OriginalFileName);
        }
        catch
        {
            // File() может упасть до передачи потока — тогда закрываем сами.
            await download.DisposeAsync();
            throw;
        }
    }
}