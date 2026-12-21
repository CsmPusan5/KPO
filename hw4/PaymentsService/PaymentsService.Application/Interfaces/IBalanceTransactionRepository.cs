using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

public interface IBalanceTransactionRepository
{
    Task AddAsync(BalanceTransaction transaction, CancellationToken ct = default);
}
