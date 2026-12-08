using Gateway.UseCases.Submissions;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Web.Controllers;

[ApiController]
[Route("api/artifacts")]
public sealed class ArtifactsController : ControllerBase
{
    private readonly DownloadArtifactUseCase _download;

    public ArtifactsController(DownloadArtifactUseCase download) => _download = download;

    [HttpGet("{id:guid}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var artifact = await _download.ExecuteAsync(id, ct);
        try
        {
            return File(
                fileStream: artifact.Content,
                contentType: artifact.ContentType,
                fileDownloadName: artifact.FileName);
        }
        catch
        {
            await artifact.DisposeAsync();
            throw;
        }
    }
}