using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Application.Services;

public class DepositService
{
    private readonly IAccountRepository _accounts;
    private readonly IBalanceTransactionRepository _transactions;
    private readonly IUnitOfWork _unitOfWork;

    public DepositService(
        IAccountRepository accounts,
        IBalanceTransactionRepository transactions,
        IUnitOfWork unitOfWork)
    {
        _accounts = accounts;
        _transactions = transactions;
        _unitOfWork = unitOfWork;
    }

    public async Task<BalanceDto> HandleAsync(Guid userId, decimal amount, CancellationToken ct)
    {
        Account.ValidateAmount(amount);
        decimal balance = 0m;
        Guid accountId = Guid.Empty;

        await _unitOfWork.ExecuteInTransactionAsync(async txCt =>
        {
            var account = await _accounts.GetByUserIdAsync(userId, txCt)
                ?? throw new AccountNotFoundException(userId);

            accountId = account.Id;
            var updated = await _accounts.TryDepositAsync(accountId, amount, txCt);
            if (!updated)
                throw new DomainException("Maximum account balance exceeded.");

            await _transactions.AddAsync(
                BalanceTransaction.ForDeposit(accountId, amount), txCt);

            balance = await _accounts.GetBalanceByIdAsync(accountId, txCt)
                ?? throw new AccountNotFoundException(userId);
        }, ct);

        return new BalanceDto(accountId, balance);
    }
}
