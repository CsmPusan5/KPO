namespace FileAnalysisService.Infrastructure.Http;

public sealed class StoreClientOptions
{
    public string BaseUrl { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 60;
}