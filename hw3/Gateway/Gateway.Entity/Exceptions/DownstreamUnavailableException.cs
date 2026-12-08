namespace Gateway.Entity.Exceptions;

/// <summary>
/// Соседний сервис недоступен или вернул 5xx.
/// </summary>
public sealed class DownstreamUnavailableException : Exception
{
    public string ServiceName { get; }

    public DownstreamUnavailableException(string serviceName, string reason, Exception? inner = null)
        : base($"{serviceName} is unavailable: {reason}", inner)
    {
        ServiceName = serviceName;
    }
}