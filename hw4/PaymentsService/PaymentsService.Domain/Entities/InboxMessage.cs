using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;
public class InboxMessage
{
    public Guid MessageId { get; private set; }

    public string Type { get; private set; } = null!;

    public DateTime ReceivedAt { get; private set; }

    private InboxMessage() { }

    public static InboxMessage Create(Guid messageId, string type)
    {
        if (messageId == Guid.Empty)
            throw new DomainException("MessageId is required.");
        if (string.IsNullOrWhiteSpace(type))
            throw new DomainException("Message type is required.");

        return new InboxMessage
        {
            MessageId = messageId,
            Type = type,
            ReceivedAt = DateTime.UtcNow
        };
    }
}
