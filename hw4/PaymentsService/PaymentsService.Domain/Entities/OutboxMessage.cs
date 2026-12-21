using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;

public class OutboxMessage
{
    public Guid Id { get; private set; }
    public string Type { get; private set; } = null!;
    public string Payload { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public int RetryCount { get; private set; }
    public string? LastError { get; private set; }

    private OutboxMessage() { }

    public static OutboxMessage Create(string type, string payload)
    {
        if (string.IsNullOrWhiteSpace(type))
            throw new DomainException("Outbox message type is required.");
        if (string.IsNullOrWhiteSpace(payload))
            throw new DomainException("Outbox payload is required.");

        return new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = type,
            Payload = payload,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void MarkProcessed()
    {
        if (ProcessedAt is not null)
            throw new DomainException("Outbox message already processed.");

        ProcessedAt = DateTime.UtcNow;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        RetryCount++;
        LastError = string.IsNullOrWhiteSpace(error)
            ? "Unknown publishing error."
            : error[..Math.Min(error.Length, 2048)];
    }
}
