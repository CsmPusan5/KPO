using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

public interface IAccountRepository
{
    Task AddAsync(Account account, CancellationToken ct = default);
    Task<Account?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<bool> TryDebitAsync(Guid accountId, decimal amount, CancellationToken ct = default);
    Task<bool> TryDepositAsync(Guid accountId, decimal amount, CancellationToken ct = default);
    Task<decimal?> GetBalanceByIdAsync(Guid accountId, CancellationToken ct = default);
}
