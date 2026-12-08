using FileStoringService.Entity.Exceptions;

namespace FileStoringService.Entity.ValueObjects;

/// <summary>
/// Отображаемое имя студента. Нормализуется, ограничено по длине,
/// не содержит управляющих символов.
/// </summary>
public sealed record StudentName
{
    public const int MaxLength = 200;

    public string Value { get; }

    internal StudentName(string value) => Value = value;

    public static StudentName Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new DomainException("StudentName is required.");

        var trimmed = raw.Trim();
        if (trimmed.Length > MaxLength)
            throw new DomainException($"StudentName exceeds {MaxLength} characters.");
        if (trimmed.Any(char.IsControl))
            throw new DomainException("StudentName contains control characters.");

        return new StudentName(trimmed);
    }

    public override string ToString() => Value;
}