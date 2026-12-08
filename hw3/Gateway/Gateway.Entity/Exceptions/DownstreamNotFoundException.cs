namespace Gateway.Entity.Exceptions;

/// <summary>
/// Соседний сервис вернул 404. <see cref="ServiceName"/> - какой именно
/// </summary>
public sealed class DownstreamNotFoundException : Exception
{
    public string ServiceName { get; }

    public DownstreamNotFoundException(string serviceName, string resource, object key)
        : base($"{serviceName}: {resource} '{key}' was not found.")
    {
        ServiceName = serviceName;
    }
}