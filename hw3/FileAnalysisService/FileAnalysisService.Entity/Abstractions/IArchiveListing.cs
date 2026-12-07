namespace FileAnalysisService.Entity.Abstractions;

/// <summary>
/// Содержимое артефакта: список путей файлов.
/// </summary>
public sealed record ArchiveListing(bool IsArchive, IReadOnlyList<string> FilePaths);

public interface IArchiveReader
{
    /// <summary>
    /// Разобрать поток в список путей. Если не архив — вернуть
    /// <c>new ArchiveListing(false, [originalFileName])</c>.
    /// </summary>
    Task<ArchiveListing> ReadAsync(
        Stream content, string originalFileName, CancellationToken ct = default);
}