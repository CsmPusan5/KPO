using System.Text.RegularExpressions;
using FileStoringService.Entity.Exceptions;

namespace FileStoringService.Entity.ValueObjects;

/// <summary>MIME-тип вида "type/subtype". Дефолт — application/octet-stream.</summary>
public sealed record ContentType
{
    public const string Default = "application/octet-stream";

    private static readonly Regex Pattern = new(
        @"^[a-z0-9][a-z0-9!#$&^_.+-]{0,126}/[a-z0-9][a-z0-9!#$&^_.+-]{0,126}$",
        RegexOptions.Compiled);

    public string Value { get; }

    internal ContentType(string value) => Value = value;

    public static ContentType Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return new ContentType(Default);

        var lower = raw.Trim().ToLowerInvariant();
        if (!Pattern.IsMatch(lower))
            throw new DomainException($"Invalid content type '{raw}'.");

        return new ContentType(lower);
    }

    public override string ToString() => Value;
}