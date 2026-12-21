using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Services;
using PaymentsService.Domain.Exceptions;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace PaymentsService.Infrastructure.Messaging;

public sealed class OrderPaymentConsumer : BackgroundService
{
    private const int MaxRetries = 5;
    private const int RetryDelayMilliseconds = 5000;
    private const string RetryCountHeader = "x-retry-count";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<OrderPaymentConsumer> _logger;

    private IConnection? _connection;
    private IChannel? _channel;

    private string RetryQueueName => $"{_options.OrderPaymentRequestedQueue}.retry";
    private string DeadLetterQueueName => $"{_options.OrderPaymentRequestedQueue}.dead";

    public OrderPaymentConsumer(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> options,
        ILogger<OrderPaymentConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.User,
            Password = _options.Password,
            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true
        };

        _connection = await factory.CreateConnectionAsync(stoppingToken);
        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
        _channel = await _connection.CreateChannelAsync(channelOptions, stoppingToken);

        await _channel.ExchangeDeclareAsync(
            exchange: _options.Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await _channel.QueueDeclareAsync(
            queue: _options.OrderPaymentRequestedQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await _channel.QueueDeclareAsync(
            queue: RetryQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-message-ttl"] = RetryDelayMilliseconds,
                ["x-dead-letter-exchange"] = _options.Exchange,
                ["x-dead-letter-routing-key"] = _options.OrderPaymentRequestedRoutingKey
            },
            cancellationToken: stoppingToken);

        await _channel.QueueDeclareAsync(
            queue: DeadLetterQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await _channel.QueueBindAsync(
            queue: _options.OrderPaymentRequestedQueue,
            exchange: _options.Exchange,
            routingKey: _options.OrderPaymentRequestedRoutingKey,
            cancellationToken: stoppingToken);

        await _channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) => await HandleAsync(ea, stoppingToken);

        await _channel.BasicConsumeAsync(
            queue: _options.OrderPaymentRequestedQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation("OrderPaymentConsumer started. Queue: {Queue}",
            _options.OrderPaymentRequestedQueue);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task HandleAsync(BasicDeliverEventArgs ea, CancellationToken ct)
    {
        var body = Encoding.UTF8.GetString(ea.Body.Span);
        OrderPaymentRequested? message;

        try
        {
            message = JsonSerializer.Deserialize<OrderPaymentRequested>(body);
            if (message is null)
                throw new JsonException("Empty payload.");
        }
        catch (JsonException ex)
        {
            await MoveToDeadLetterAsync(ea, ex, ct);
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<ProcessOrderPaymentService>();
            await service.HandleAsync(message, ct);
            await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
        }
        catch (DomainException ex)
        {
            _logger.LogError(ex,
                "Permanent payment request error. MessageId: {MessageId}, OrderId: {OrderId}.",
                message.MessageId, message.OrderId);
            await MoveToDeadLetterAsync(ea, ex, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            try
            {
                await RetryOrDeadLetterAsync(ea, ex, ct);
            }
            catch (Exception publishException) when (!ct.IsCancellationRequested)
            {
                _logger.LogError(publishException,
                    "Could not schedule payment request retry. Requeueing original message.");
                await _channel!.BasicNackAsync(
                    ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: ct);
            }
        }
    }

    private async Task MoveToDeadLetterAsync(
        BasicDeliverEventArgs ea,
        Exception exception,
        CancellationToken ct)
    {
        var headers = ea.BasicProperties.Headers is null
            ? new Dictionary<string, object?>()
            : new Dictionary<string, object?>(ea.BasicProperties.Headers);
        headers["x-processing-error"] = Truncate(exception.Message, 512);

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = ea.BasicProperties.ContentType ?? "application/json",
            MessageId = ea.BasicProperties.MessageId,
            CorrelationId = ea.BasicProperties.CorrelationId,
            Type = ea.BasicProperties.Type,
            Headers = headers
        };

        try
        {
            await _channel!.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: DeadLetterQueueName,
                mandatory: true,
                basicProperties: properties,
                body: ea.Body,
                cancellationToken: ct);
            await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
            _logger.LogWarning(exception, "Invalid or permanently rejected payment request moved to {Queue}.",
                DeadLetterQueueName);
        }
        catch (Exception publishException) when (!ct.IsCancellationRequested)
        {
            _logger.LogError(publishException,
                "Could not move payment request to dead-letter queue. Requeueing original message.");
            await _channel!.BasicNackAsync(
                ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: ct);
        }
    }

    private async Task RetryOrDeadLetterAsync(
        BasicDeliverEventArgs ea,
        Exception exception,
        CancellationToken ct)
    {
        var retryCount = GetRetryCount(ea.BasicProperties.Headers);
        var toDeadLetter = retryCount >= MaxRetries;
        var destination = toDeadLetter ? DeadLetterQueueName : RetryQueueName;
        var headers = ea.BasicProperties.Headers is null
            ? new Dictionary<string, object?>()
            : new Dictionary<string, object?>(ea.BasicProperties.Headers);

        headers[RetryCountHeader] = retryCount + 1;
        headers["x-last-error"] = Truncate(exception.Message, 512);

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = ea.BasicProperties.ContentType ?? "application/json",
            MessageId = ea.BasicProperties.MessageId,
            CorrelationId = ea.BasicProperties.CorrelationId,
            Type = ea.BasicProperties.Type,
            Headers = headers
        };

        await _channel!.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: destination,
            mandatory: true,
            basicProperties: properties,
            body: ea.Body,
            cancellationToken: ct);

        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);

        if (toDeadLetter)
        {
            _logger.LogError(exception,
                "Payment request moved to dead-letter queue {Queue} after {Retries} retries.",
                destination, retryCount);
        }
        else
        {
            _logger.LogWarning(exception,
                "Payment request scheduled for retry {Retry}/{MaxRetries}.",
                retryCount + 1, MaxRetries);
        }
    }

    private static int GetRetryCount(IDictionary<string, object?>? headers)
    {
        if (headers is null || !headers.TryGetValue(RetryCountHeader, out var value))
            return 0;

        return int.TryParse(
            Convert.ToString(value, CultureInfo.InvariantCulture),
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out var count)
            ? Math.Max(0, count)
            : 0;
    }

    private static string Truncate(string value, int length)
        => value.Length <= length ? value : value[..length];

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        if (_channel is not null)
            await _channel.DisposeAsync();
        if (_connection is not null)
            await _connection.DisposeAsync();
    }
}
