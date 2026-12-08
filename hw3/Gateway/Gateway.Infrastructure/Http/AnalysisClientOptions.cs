namespace Gateway.Infrastructure.Http;

public sealed class AnalysisClientOptions
{
    public string BaseUrl { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 90;
}