using OrdersService.Domain.Exceptions;
using OrdersService.Domain.ValueObjects;

namespace OrdersService.Domain.Entities;

public sealed class Order
{
    public const decimal MaxAmount = 9999999999999999.99m;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public decimal Amount { get; private set; }
    public string Description { get; private set; } = null!;
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Order() { }

    public Order(
        Guid id,
        Guid userId,
        decimal amount,
        string description,
        DateTime createdAt)
    {
        if (id == Guid.Empty || userId == Guid.Empty)
            throw new UserIdRequiredException();
        ValidateAmount(amount);
        if (string.IsNullOrWhiteSpace(description) || description.Length > 1024)
            throw new InvalidOrderDescriptionException();

        Id = id;
        UserId = userId;
        Amount = amount;
        Description = description;
        Status = OrderStatus.NEW;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public static Order Restore(
        Guid id,
        Guid userId,
        decimal amount,
        string description,
        OrderStatus status,
        DateTime createdAt,
        DateTime updatedAt)
    {
        return new Order
        {
            Id = id,
            UserId = userId,
            Amount = amount,
            Description = description,
            Status = status,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt
        };
    }

    public void MarkAsFinished(DateTime now) => Transition(OrderStatus.FINISHED, now);

    public void MarkAsCancelled(DateTime now) => Transition(OrderStatus.CANCELLED, now);

    private static void ValidateAmount(decimal amount)
    {
        if (amount < 0.01m || amount > MaxAmount || amount != decimal.Round(amount, 2))
            throw new InvalidAmountException();
    }

    private void Transition(OrderStatus target, DateTime now)
    {
        if (!target.IsFinalStatus())
            throw new InvalidStatusTransitionException(Status, target);

        if (Status.IsFinalStatus())
        {
            if (Status == target)
                return;
            throw new StatusConflictException(Status, target);
        }

        Status = target;
        UpdatedAt = now;
    }
}
