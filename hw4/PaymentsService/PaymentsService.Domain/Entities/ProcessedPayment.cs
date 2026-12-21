using PaymentsService.Domain.Enums;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;
public class ProcessedPayment
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid AccountId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentResult Result { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime ProcessedAt { get; private set; }

    private ProcessedPayment() { }

    public static ProcessedPayment Success(Guid orderId, Guid accountId, decimal amount)
    {
        if (orderId == Guid.Empty)
            throw new DomainException("OrderId is required.");
        if (accountId == Guid.Empty)
            throw new DomainException("AccountId is required.");
        Account.ValidateAmount(amount);

        return new ProcessedPayment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            AccountId = accountId,
            Amount = amount,
            Result = PaymentResult.Success,
            ProcessedAt = DateTime.UtcNow
        };
    }

    public static ProcessedPayment Failed(Guid orderId, Guid accountId, decimal amount, string reason)
    {
        if (orderId == Guid.Empty)
            throw new DomainException("OrderId is required.");
        Account.ValidateAmount(amount);
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Failure reason is required.");

        return new ProcessedPayment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            AccountId = accountId,
            Amount = amount,
            Result = PaymentResult.Failed,
            FailureReason = reason,
            ProcessedAt = DateTime.UtcNow
        };
    }
}
