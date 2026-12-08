using FileStoringService.Entity.Exceptions;

namespace FileStoringService.Entity.ValueObjects;

/// <summary>
/// Оригинальное имя загруженного файла. Нормализуется (в т.ч. отсекается путь,
/// если клиент прислал "dir/file.zip"), валидируется на path traversal.
/// </summary>
public sealed record FileName
{
    public const int MaxLength = 255;

    public string Value { get; }

    internal FileName(string value) => Value = value;

    public static FileName Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new DomainException("File name is required.");

        var name = raw.Replace('\\', '/');
        var idx = name.LastIndexOf('/');
        if (idx >= 0) name = name[(idx + 1)..];

        name = name.Trim();

        if (name.Length == 0 || name == "." || name == "..")
            throw new DomainException($"Invalid file name '{raw}'.");
        if (name.Length > MaxLength)
            throw new DomainException($"File name exceeds {MaxLength} characters.");
        if (name.Any(char.IsControl))
            throw new DomainException("File name contains control characters.");

        return new FileName(name);
    }

    public override string ToString() => Value;
}