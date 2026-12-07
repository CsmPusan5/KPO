using System.Text.RegularExpressions;
using FileStoringService.Entity.Exceptions;

namespace FileStoringService.Entity.ValueObjects;

/// <summary>SHA-256 в hex-форме: ровно 64 символа, нормализован в нижний регистр.</summary>
public sealed record Sha256Hash
{
    private static readonly Regex Pattern = new("^[a-f0-9]{64}$", RegexOptions.Compiled);

    public string Value { get; }

    internal Sha256Hash(string value) => Value = value;

    public static Sha256Hash Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new DomainException("Sha256 is required.");

        var lower = raw.Trim().ToLowerInvariant();
        if (!Pattern.IsMatch(lower))
            throw new DomainException("Sha256 must be 64 hex characters.");

        return new Sha256Hash(lower);
    }

    public override string ToString() => Value;
}