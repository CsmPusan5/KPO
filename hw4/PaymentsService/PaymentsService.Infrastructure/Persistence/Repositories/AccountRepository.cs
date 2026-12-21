using Microsoft.EntityFrameworkCore;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Infrastructure.Persistence.Repositories;

public class AccountRepository : IAccountRepository
{
    private readonly PaymentsDbContext _context;

    public AccountRepository(PaymentsDbContext context) => _context = context;

    public async Task AddAsync(Account account, CancellationToken ct = default)
        => await _context.Accounts.AddAsync(account, ct);

    public async Task<Account?> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
        => await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId, ct);

    public Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken ct = default)
        => _context.Accounts.AnyAsync(a => a.UserId == userId, ct);

    public async Task<bool> TryDebitAsync(Guid accountId, decimal amount, CancellationToken ct = default)
    {
        var affected = await _context.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE accounts
            SET balance = balance - {amount}, updated_at = NOW()
            WHERE id = {accountId} AND balance >= {amount}
            """, ct);

        return affected == 1;
    }

    public async Task<bool> TryDepositAsync(Guid accountId, decimal amount, CancellationToken ct = default)
    {
        var affected = await _context.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE accounts
            SET balance = balance + {amount}, updated_at = NOW()
            WHERE id = {accountId}
              AND balance <= {Account.MaxBalance - amount}
            """, ct);

        return affected == 1;
    }

    public Task<decimal?> GetBalanceByIdAsync(Guid accountId, CancellationToken ct = default)
        => _context.Accounts
            .AsNoTracking()
            .Where(a => a.Id == accountId)
            .Select(a => (decimal?)a.Balance)
            .SingleOrDefaultAsync(ct);

}
