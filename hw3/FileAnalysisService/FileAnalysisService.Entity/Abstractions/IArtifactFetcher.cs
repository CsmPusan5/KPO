namespace FileAnalysisService.Entity.Abstractions;

// Что приходит из Store: поток + метаданные.
public sealed record FetchedArtifact(
    Stream Content,
    string OriginalFileName,
    string ContentType,
    long SizeBytes) : IAsyncDisposable
{
    public ValueTask DisposeAsync() => Content.DisposeAsync();
}

// Порт для артефакта
public interface IArtifactFetcher
{
    // Скачать артефакт по идентификатору.
    Task<FetchedArtifact> FetchAsync(Guid artifactId, CancellationToken ct = default);
}