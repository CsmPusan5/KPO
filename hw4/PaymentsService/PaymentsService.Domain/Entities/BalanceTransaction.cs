using PaymentsService.Domain.Enums;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;

public class BalanceTransaction
{
    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public decimal Amount { get; private set; }
    public BalanceTransactionType Type { get; private set; }
    public Guid? OrderId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private BalanceTransaction() { }

    public static BalanceTransaction ForDeposit(Guid accountId, decimal amount)
    {
        ValidateAccount(accountId);
        Account.ValidateAmount(amount);

        return new BalanceTransaction
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Amount = amount,
            Type = BalanceTransactionType.Deposit,
            CreatedAt = DateTime.UtcNow
        };
    }

    public static BalanceTransaction ForPayment(Guid accountId, decimal amount, Guid orderId)
    {
        ValidateAccount(accountId);
        if (orderId == Guid.Empty)
            throw new DomainException("OrderId is required.");
        Account.ValidateAmount(amount);

        return new BalanceTransaction
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Amount = -amount,
            Type = BalanceTransactionType.Payment,
            OrderId = orderId,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static void ValidateAccount(Guid accountId)
    {
        if (accountId == Guid.Empty)
            throw new DomainException("AccountId is required.");
    }
}
