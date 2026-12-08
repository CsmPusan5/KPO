namespace Gateway.Entity.Dtos.Store;

/// <summary>
/// Открытый поток артефакта из Store.
/// </summary>
public sealed class StoreArtifactStream : IAsyncDisposable
{
    private readonly Stream _content;
    private readonly IDisposable? _owner;

    public StoreArtifactStream(
        Stream content, string fileName, string contentType,
        long? sizeBytes, IDisposable? owner = null)
    {
        _content = content;
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        _owner = owner;
    }

    public Stream Content => _content;
    public string FileName { get; }
    public string ContentType { get; }
    public long? SizeBytes { get; }

    public async ValueTask DisposeAsync()
    {
        await _content.DisposeAsync();
        _owner?.Dispose();
    }
}