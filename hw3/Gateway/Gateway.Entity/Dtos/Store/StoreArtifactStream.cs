namespace Gateway.Entity.Dtos.Store;

/// <summary>
/// Открытый поток артефакта из Store. Реализует IAsyncDisposable,
/// чтобы Web-слой мог делать await using и закрывать поток после File().
/// </summary>
public sealed record StoreArtifactStream(
    Stream Content,
    string FileName,
    string ContentType,
    long? SizeBytes) : IAsyncDisposable
{
    public ValueTask DisposeAsync() => Content.DisposeAsync();
}