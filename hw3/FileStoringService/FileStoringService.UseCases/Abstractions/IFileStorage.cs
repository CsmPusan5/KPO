using FileStoringService.Entity.ValueObjects;

namespace FileStoringService.UseCases.Abstractions;

/// <summary>Метаданные только что записанного файла — результат SaveAsync.</summary>
public sealed record StoredFile(
    string? StorageKey,
    Sha256Hash Sha256,
    long SizeBytes);

public interface IFileStorage
{
    /// <summary>
    /// Пишет содержимое потока в хранилище. Не владеет и не закрывает <paramref name="content"/>.
    /// Если размер превысил <paramref name="maxBytes"/> - прерывает запись и бросает
    /// <see cref="StorageLimitExceededException"/>, не оставляя мусора на диске.
    /// </summary>
    Task<StoredFile> SaveAsync(Stream content, long maxBytes, CancellationToken ct = default);

    /// <summary>Открывает поток на чтение. Владелец результата - вызывающая сторона.</summary>
    Task<Stream> OpenReadAsync(string? key, CancellationToken ct = default);

    /// <summary>Удаляет файл. Идемпотентно.</summary>
    Task DeleteAsync(string? key, CancellationToken ct = default);
}   