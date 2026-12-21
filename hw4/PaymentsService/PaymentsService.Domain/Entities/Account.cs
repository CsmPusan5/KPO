using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;

public class Account
{
    public const decimal MaxBalance = 9999999999999999.99m;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public decimal Balance { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Account() { }

    public static Account Create(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new DomainException("UserId is required.");

        return new Account
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Balance = 0m,
            CreatedAt = DateTime.UtcNow
        };
    }

    public static void ValidateAmount(decimal amount)
    {
        if (amount <= 0m || amount > MaxBalance)
            throw new DomainException("Amount must be between 0.01 and 9999999999999999.99.");

        if (amount != decimal.Round(amount, 2))
            throw new DomainException("Amount must have at most 2 decimal places.");
    }

    public void Deposit(decimal amount)
    {
        ValidateAmount(amount);
        if (Balance > MaxBalance - amount)
            throw new DomainException("Maximum account balance exceeded.");

        Balance += amount;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool CanDebit(decimal amount) => amount > 0m && Balance >= amount;

    public void Debit(decimal amount)
    {
        ValidateAmount(amount);
        if (Balance < amount)
            throw new DomainException($"Insufficient funds: balance {Balance}, required {amount}.");

        Balance -= amount;
        UpdatedAt = DateTime.UtcNow;
    }
}
