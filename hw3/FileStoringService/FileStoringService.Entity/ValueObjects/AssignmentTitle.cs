using FileStoringService.Entity.Exceptions;

namespace FileStoringService.Entity.ValueObjects;

public sealed record AssignmentTitle
{
    public const int MaxLength = 200;

    public string Value { get; }

    internal AssignmentTitle(string value) => Value = value;

    public static AssignmentTitle Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new DomainException("Assignment title is required.");

        var trimmed = raw.Trim();
        if (trimmed.Length > MaxLength)
            throw new DomainException($"Assignment title exceeds {MaxLength} characters.");
        if (trimmed.Any(char.IsControl))
            throw new DomainException("Assignment title contains control characters.");

        return new AssignmentTitle(trimmed);
    }

    public override string ToString() => Value;
}