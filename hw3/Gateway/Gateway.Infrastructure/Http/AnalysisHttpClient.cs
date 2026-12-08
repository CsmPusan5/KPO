using System.Net;
using System.Net.Http.Json;
using Gateway.Entity.Abstractions;
using Gateway.Entity.Dtos.Analysis;
using Gateway.Entity.Exceptions;

namespace Gateway.Infrastructure.Http;

internal sealed class AnalysisHttpClient : IAnalysisClient
{
    private const string ServiceName = "File Analysis Service";
    private readonly HttpClient _http;

    public AnalysisHttpClient(HttpClient http) => _http = http;

    public async Task<AnalysisReportDto> AnalyzeAsync(
        Guid submissionId, Guid artifactId, Guid assignmentId,
        string studentId, string studentName,
        CancellationToken ct = default)
    {
        var body = new
        {
            submissionId,
            artifactId,
            assignmentId,
            studentId,
            studentName
        };

        using var response = await SendAsync(
            () => _http.PostAsJsonAsync("/analyses", body, ct), ct);
        await EnsureSuccess(response, "analysis", submissionId);
        return await ReadJson<AnalysisReportDto>(response, ct);
    }

    public async Task<AnalysisReportDto> GetReportAsync(
        Guid reportId, CancellationToken ct = default)
    {
        using var response = await SendAsync(
            () => _http.GetAsync($"/reports/{reportId}", ct), ct);
        await EnsureSuccess(response, "report", reportId);
        return await ReadJson<AnalysisReportDto>(response, ct);
    }

    public async Task<IReadOnlyList<AnalysisReportDto>> GetReportsByAssignmentAsync(
        Guid assignmentId, CancellationToken ct = default)
    {
        using var response = await SendAsync(
            () => _http.GetAsync($"/assignments/{assignmentId}/reports", ct), ct);
        await EnsureSuccess(response, "assignment", assignmentId);
        return await ReadJson<List<AnalysisReportDto>>(response, ct);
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

    private static async Task<string> SafeRead(HttpResponseMessage response)
    {
        try { return await response.Content.ReadAsStringAsync(); }
        catch { return "<no body>"; }
    }

    private static string Trim(string s) =>
        s.Length <= 300 ? s : s[..300] + "...";
}