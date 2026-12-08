using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Gateway.Entity.Abstractions;
using Gateway.Entity.Dtos.Store;
using Gateway.Entity.Exceptions;

namespace Gateway.Infrastructure.Http;

internal sealed class StoreHttpClient : IStoreClient
{
    private const string ServiceName = "File Storing Service";
    private readonly HttpClient _http;

    public StoreHttpClient(HttpClient http) => _http = http;

    // Assignments
    public async Task<StoreAssignmentDto> CreateAssignmentAsync(
        string code, string title, CancellationToken ct = default)
    {
        using var response = await SendAsync(
            () => _http.PostAsJsonAsync("/assignments", new { code, title }, ct), ct);
        await EnsureSuccess(response, "assignment", code);
        return await ReadJson<StoreAssignmentDto>(response, ct);
    }

    public async Task<StoreAssignmentDto> GetAssignmentAsync(
        Guid assignmentId, CancellationToken ct = default)
    {
        using var response = await SendAsync(
            () => _http.GetAsync($"/assignments/{assignmentId}", ct), ct);
        await EnsureSuccess(response, "assignment", assignmentId);
        return await ReadJson<StoreAssignmentDto>(response, ct);
    }

    // Submissions
    public async Task<StoreSubmissionDto> CreateSubmissionAsync(
        Stream file, string fileName, string? contentType,
        Guid assignmentId, string studentId, string studentName,
        CancellationToken ct = default)
    {
        using var multipart = new MultipartFormDataContent();

        var fileContent = new StreamContent(file);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        multipart.Add(fileContent, "file", fileName);
        multipart.Add(new StringContent(assignmentId.ToString()), "assignment_id");
        multipart.Add(new StringContent(studentId), "student_id");
        multipart.Add(new StringContent(studentName), "student_name");

        using var response = await SendAsync(
            () => _http.PostAsync("/submissions", multipart, ct), ct);
        await EnsureSuccess(response, "assignment", assignmentId);
        return await ReadJson<StoreSubmissionDto>(response, ct);
    }

    public async Task<StoreSubmissionDto> GetSubmissionAsync(
        Guid submissionId, CancellationToken ct = default)
    {
        using var response = await SendAsync(
            () => _http.GetAsync($"/submissions/{submissionId}", ct), ct);
        await EnsureSuccess(response, "submission", submissionId);
        return await ReadJson<StoreSubmissionDto>(response, ct);
    }

    public async Task<IReadOnlyList<StoreSubmissionDto>> GetSubmissionsByAssignmentAsync(
        Guid assignmentId, CancellationToken ct = default)
    {
        using var response = await SendAsync(
            () => _http.GetAsync($"/assignments/{assignmentId}/submissions", ct), ct);
        await EnsureSuccess(response, "assignment", assignmentId);
        return await ReadJson<List<StoreSubmissionDto>>(response, ct);
    }

    // Artifacts 
    public async Task<StoreArtifactStream> DownloadArtifactAsync(
        Guid artifactId, CancellationToken ct = default)
    {
        var response = await SendAsync(
            () => _http.GetAsync($"/artifacts/{artifactId}/download",
                HttpCompletionOption.ResponseHeadersRead, ct), ct);
        try
        {
            await EnsureSuccess(response, "artifact", artifactId);

            var stream = await response.Content.ReadAsStreamAsync(ct);
            var fileName = ExtractFileName(response) ?? $"{artifactId}.bin";
            var contentType = response.Content.Headers.ContentType?.MediaType
                            ?? "application/octet-stream";
            var sizeBytes = response.Content.Headers.ContentLength;

            // response переезжает во владение StoreArtifactStream —
            // закроется в DisposeAsync, после того как MVC дочитает поток.
            return new StoreArtifactStream(
                stream, fileName, contentType, sizeBytes, owner: response);
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    // Helpers

    private async Task<HttpResponseMessage> SendAsync(
        Func<Task<HttpResponseMessage>> call, CancellationToken ct)
    {
        try
        {
            return await call();
        }
        catch (HttpRequestException ex)
        {
            throw new DownstreamUnavailableException(ServiceName,
                $"network error: {ex.Message}", ex);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new DownstreamUnavailableException(ServiceName, "request timed out");
        }
    }

    private static async Task EnsureSuccess(
        HttpResponseMessage response, string resource, object key)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new DownstreamNotFoundException(ServiceName, resource, key);

        if (!response.IsSuccessStatusCode)
        {
            var body = await SafeRead(response);
            throw new DownstreamUnavailableException(ServiceName,
                $"HTTP {(int)response.StatusCode}: {Trim(body)}");
        }
    }

    private static async Task<T> ReadJson<T>(HttpResponseMessage response, CancellationToken ct)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
        return value ?? throw new DownstreamUnavailableException(ServiceName,
            "empty response body");
    }

    private static string? ExtractFileName(HttpResponseMessage response)
    {
        var cd = response.Content.Headers.ContentDisposition;
        if (cd is null) return null;
        var raw = cd.FileName;
        return string.IsNullOrWhiteSpace(raw) ? null : raw.Trim('"');
    }

    private static async Task<string> SafeRead(HttpResponseMessage response)
    {
        try { return await response.Content.ReadAsStringAsync(); }
        catch { return "<no body>"; }
    }

    private static string Trim(string s) =>
        s.Length <= 300 ? s : s[..300] + "...";
}