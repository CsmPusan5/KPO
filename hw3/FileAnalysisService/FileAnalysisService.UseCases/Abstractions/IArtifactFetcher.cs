namespace FileAnalysisService.UseCases.Abstractions;

public sealed record FetchedArtifact(
    Stream Content,
    string OriginalFileName,
    string ContentType,
    long SizeBytes) : IAsyncDisposable
{
    public ValueTask DisposeAsync() => Content.DisposeAsync();
}

public interface IArtifactFetcher
{
    /// <summary>
    /// Скачать артефакт из Store. Бросает <see cref="Exceptions.ArtifactUnavailableException"/>,
    /// если Store вернул 404 (артефакта нет) или 502 (Store недоступен).
    /// </summary>
    Task<FetchedArtifact> FetchAsync(Guid artifactId, CancellationToken ct = default);
}