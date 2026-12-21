using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Application.Services;

public class CreateAccountService
{
    private readonly IAccountRepository _accounts;
    private readonly IUnitOfWork _unitOfWork;

    public CreateAccountService(IAccountRepository accounts, IUnitOfWork unitOfWork)
    {
        _accounts = accounts;
        _unitOfWork = unitOfWork;
    }

    public async Task<AccountDto> HandleAsync(Guid userId, CancellationToken ct)
    {
        if (await _accounts.ExistsByUserIdAsync(userId, ct))
            throw new AccountAlreadyExistsException(userId);

        var account = Account.Create(userId);

        await _accounts.AddAsync(account, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return AccountDto.From(account);
    }
}
