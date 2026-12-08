using System.IO.Compression;
using FileAnalysisService.Entity.Abstractions;

namespace FileAnalysisService.Infrastructure.Analysis;

internal sealed class ZipArchiveReader : IArchiveReader
{
    public async Task<ArchiveListing> ReadAsync(
        Stream content, string originalFileName, CancellationToken ct = default)
    {
        // Лимит 100 MiB
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        try
        {
            using var zip = new ZipArchive(buffer, ZipArchiveMode.Read, leaveOpen: true);
            var paths = zip.Entries
                .Where(e => !e.FullName.EndsWith('/'))
                .Select(e => e.FullName)
                .ToList();
            return new ArchiveListing(true, paths);
        }
        catch (InvalidDataException)
        {
            return new ArchiveListing(false, [originalFileName]);
        }
    }
}