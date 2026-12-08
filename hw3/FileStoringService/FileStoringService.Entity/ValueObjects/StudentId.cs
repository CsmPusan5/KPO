using System.Text.RegularExpressions;
using FileStoringService.Entity.Exceptions;

namespace FileStoringService.Entity.ValueObjects;

/// <summary>
/// Идентификатор студента (например "b22-501-01" или "ivanov").
/// Нормализуется (trim), проверяется на формат при создании.
/// </summary>
public sealed record StudentId
{
    private static readonly Regex Pattern = new(
        @"^[A-Za-z0-9][A-Za-z0-9\-_]{2,31}$",
        RegexOptions.Compiled);

    public string Value { get; }

    internal StudentId(string value) => Value = value;

    public static StudentId Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new DomainException("StudentId is required.");

        var trimmed = raw.Trim();
        if (!Pattern.IsMatch(trimmed))
            throw new DomainException(
                $"StudentId '{raw}' has invalid format. Allowed: letters, digits, '-', '_' (3..32 chars).");

        return new StudentId(trimmed);
    }

    public override string ToString() => Value;
}