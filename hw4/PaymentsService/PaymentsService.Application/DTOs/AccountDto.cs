using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.DTOs;

public record AccountDto(Guid Id, Guid UserId, decimal Balance, DateTime CreatedAt)
{
    public static AccountDto From(Account account) => new(
        account.Id, account.UserId, account.Balance, account.CreatedAt);
}
