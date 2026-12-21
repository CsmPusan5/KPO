using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;

namespace PaymentsService.Application.Services;

public class GetBalanceService
{
    private readonly IAccountRepository _accounts;

    public GetBalanceService(IAccountRepository accounts) => _accounts = accounts;

    public async Task<BalanceDto?> HandleAsync(Guid userId, CancellationToken ct)
    {
        var account = await _accounts.GetByUserIdAsync(userId, ct);
        return account is null ? null : new BalanceDto(account.Id, account.Balance);
    }
}
