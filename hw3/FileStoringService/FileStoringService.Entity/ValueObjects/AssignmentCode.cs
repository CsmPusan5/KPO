using System.Text.RegularExpressions;
using FileStoringService.Entity.Exceptions;

namespace FileStoringService.Entity.ValueObjects;

/// <summary>Короткий код задания: "HW-1", "DZ-2", "hw_03".</summary>
public sealed record AssignmentCode
{
    private static readonly Regex Pattern = new(
        @"^[A-Za-z]{1,8}[-_]?[0-9]{1,4}$",
        RegexOptions.Compiled);

    public string Value { get; }

    internal AssignmentCode(string value) => Value = value;

    public static AssignmentCode Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new DomainException("Assignment code is required.");

        var trimmed = raw.Trim();
        if (!Pattern.IsMatch(trimmed))
            throw new DomainException(
                $"Assignment code '{raw}' has invalid format (expected e.g. 'HW-1').");

        return new AssignmentCode(trimmed.ToUpperInvariant());
    }

    public override string ToString() => Value;
}