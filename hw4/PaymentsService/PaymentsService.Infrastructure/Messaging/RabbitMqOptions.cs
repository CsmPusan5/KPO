namespace PaymentsService.Infrastructure.Messaging;

public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string User { get; set; } = "app";
    public string Password { get; set; } = "app_password";

    public string Exchange { get; set; } = "payments";

    public string OrderPaymentRequestedQueue { get; set; } = "orders.payment.requested";

    public string OrderPaymentRequestedRoutingKey { get; set; } = "orders.payment.requested";

    public string PaymentProcessedRoutingKey { get; set; } = "payments.payment.processed";
}
