namespace OrdersService.Infrastructure.MessageBroker;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string User { get; set; } = "app";
    public string Password { get; set; } = "app_password";

    public string Exchange { get; set; } = "payments";

    public string PaymentResultQueue { get; set; } = "payments.payment.processed";

    public string PaymentResultRoutingKey { get; set; } = "payments.payment.processed";

    public string PaymentRequestRoutingKey { get; set; } = "orders.payment.requested";
}
