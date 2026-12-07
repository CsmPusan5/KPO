using System.Net;
using FileAnalysisService.UseCases.Abstractions;
using FileAnalysisService.UseCases.Exceptions;

namespace FileAnalysisService.Infrastructure.Http;

internal sealed class StoreHttpArtifactFetcher : IArtifactFetcher
{
    private readonly HttpClient _http;

    public StoreHttpArtifactFetcher(HttpClient http) => _http = http;

    public async Task<FetchedArtifact> FetchAsync(Guid artifactId, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(
                $"/artifacts/{artifactId}/download",
                HttpCompletionOption.ResponseHeadersRead,
                ct);
        }
        catch (HttpRequestException ex)
        {
            throw new ArtifactUnavailableException(artifactId,
                $"File Storing Service unreachable: {ex.Message}", isNotFound: false);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new ArtifactUnavailableException(artifactId,
                "File Storing Service request timed out.", isNotFound: false);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new ArtifactUnavailableException(artifactId,
                    $"Artifact '{artifactId}' not found in File Storing Service.", isNotFound: true);

            if (!response.IsSuccessStatusCode)
                throw new ArtifactUnavailableException(artifactId,
                    $"File Storing Service returned HTTP {(int)response.StatusCode}.", isNotFound: false);

            var stream = await response.Content.ReadAsStreamAsync(ct);
            var fileName = ExtractFileName(response) ?? $"{artifactId}.bin";
            var contentType = response.Content.Headers.ContentType?.MediaType
                              ?? "application/octet-stream";
            var sizeBytes = response.Content.Headers.ContentLength ?? -1;

            return new FetchedArtifact(stream, fileName, contentType, sizeBytes);
        }
    }

    private static string? ExtractFileName(HttpResponseMessage response)
    {
        var cd = response.Content.Headers.ContentDisposition;
        if (cd is null) return null;

        var raw = cd.FileName;
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return raw.Trim('"');
    }
}