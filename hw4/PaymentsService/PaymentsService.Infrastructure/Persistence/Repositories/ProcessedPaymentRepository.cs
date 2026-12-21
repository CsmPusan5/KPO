using Microsoft.EntityFrameworkCore;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Infrastructure.Persistence.Repositories;

public class ProcessedPaymentRepository : IProcessedPaymentRepository
{
    private readonly PaymentsDbContext _context;

    public ProcessedPaymentRepository(PaymentsDbContext context) => _context = context;

    public async Task AddAsync(ProcessedPayment payment, CancellationToken ct = default)
        => await _context.ProcessedPayments.AddAsync(payment, ct);

    public Task<ProcessedPayment?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default)
        => _context.ProcessedPayments.SingleOrDefaultAsync(p => p.OrderId == orderId, ct);

}
