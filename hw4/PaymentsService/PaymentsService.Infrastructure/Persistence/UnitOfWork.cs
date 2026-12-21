using Microsoft.EntityFrameworkCore;
using PaymentsService.Application.Interfaces;

namespace PaymentsService.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly PaymentsDbContext _context;

    public UnitOfWork(PaymentsDbContext context) => _context = context;

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _context.SaveChangesAsync(ct);

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken ct = default)
    {
        if (_context.Database.CurrentTransaction is not null)
        {
            await action(ct);
            await _context.SaveChangesAsync(ct);
            return;
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            await action(ct);
            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}
