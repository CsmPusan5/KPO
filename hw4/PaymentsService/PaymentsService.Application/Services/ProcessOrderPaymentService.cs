using System.Text.Json;
using Microsoft.Extensions.Logging;
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Application.Services;

public class ProcessOrderPaymentService
{
    private readonly IAccountRepository _accounts;
    private readonly IBalanceTransactionRepository _balanceTransactions;
    private readonly IProcessedPaymentRepository _processedPayments;
    private readonly IInboxRepository _inbox;
    private readonly IOutboxRepository _outbox;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ProcessOrderPaymentService> _logger;

    public ProcessOrderPaymentService(
        IAccountRepository accounts,
        IBalanceTransactionRepository balanceTransactions,
        IProcessedPaymentRepository processedPayments,
        IInboxRepository inbox,
        IOutboxRepository outbox,
        IUnitOfWork unitOfWork,
        ILogger<ProcessOrderPaymentService> logger)
    {
        _accounts = accounts;
        _balanceTransactions = balanceTransactions;
        _processedPayments = processedPayments;
        _inbox = inbox;
        _outbox = outbox;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task HandleAsync(OrderPaymentRequested message, CancellationToken ct)
    {
        ValidateMessage(message);

        if (await _inbox.ExistsAsync(message.MessageId, ct))
        {
            _logger.LogInformation("Duplicate payment message {MessageId}.", message.MessageId);
            return;
        }

        await _unitOfWork.ExecuteInTransactionAsync(async txCt =>
        {
            if (await _inbox.ExistsAsync(message.MessageId, txCt))
                return;

            var existingPayment = await _processedPayments.GetByOrderIdAsync(message.OrderId, txCt);
            if (existingPayment is not null)
            {
                await AddResultToOutboxAsync(existingPayment, txCt);
                await _inbox.AddAsync(
                    InboxMessage.Create(message.MessageId, nameof(OrderPaymentRequested)), txCt);
                _logger.LogInformation(
                    "Payment for order {OrderId} already exists. Re-publishing its result.",
                    message.OrderId);
                return;
            }

            var account = await _accounts.GetByUserIdAsync(message.UserId, txCt);
            ProcessedPayment processed;

            if (account is null)
            {
                processed = ProcessedPayment.Failed(
                    message.OrderId, Guid.Empty, message.Amount, "Account not found");
            }
            else if (await _accounts.TryDebitAsync(account.Id, message.Amount, txCt))
            {
                processed = ProcessedPayment.Success(
                    message.OrderId, account.Id, message.Amount);

                await _balanceTransactions.AddAsync(
                    BalanceTransaction.ForPayment(account.Id, message.Amount, message.OrderId), txCt);
            }
            else
            {
                processed = ProcessedPayment.Failed(
                    message.OrderId, account.Id, message.Amount, "Insufficient funds");
            }

            await _processedPayments.AddAsync(processed, txCt);
            await AddResultToOutboxAsync(processed, txCt);
            await _inbox.AddAsync(
                InboxMessage.Create(message.MessageId, nameof(OrderPaymentRequested)), txCt);
        }, ct);
    }

    private Task AddResultToOutboxAsync(ProcessedPayment payment, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new PaymentProcessed
        {
            MessageId = Guid.NewGuid(),
            OrderId = payment.OrderId,
            Result = payment.Result.ToString(),
            Reason = payment.FailureReason,
            OccurredAt = payment.ProcessedAt
        });

        return _outbox.AddAsync(
            OutboxMessage.Create(PaymentEventTypes.PaymentProcessed, payload), ct);
    }

    private static void ValidateMessage(OrderPaymentRequested message)
    {
        if (message.MessageId == Guid.Empty)
            throw new DomainException("MessageId is required.");
        if (message.OrderId == Guid.Empty)
            throw new DomainException("OrderId is required.");
        if (message.UserId == Guid.Empty)
            throw new DomainException("UserId is required.");

        Account.ValidateAmount(message.Amount);
    }
}
