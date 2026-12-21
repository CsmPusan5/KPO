using System.Text.Json.Serialization;

namespace PaymentsService.Application.DTOs;
public record PaymentProcessed
{
    [JsonPropertyName("messageId")]
    public Guid MessageId { get; init; }

    [JsonPropertyName("orderId")]
    public Guid OrderId { get; init; }

    [JsonPropertyName("result")]
    public string Result { get; init; } = null!;

    [JsonPropertyName("reason")]
    public string? Reason { get; init; }

    [JsonPropertyName("occurredAt")]
    public DateTime OccurredAt { get; init; }
}