using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

public interface IProcessedPaymentRepository
{
    Task AddAsync(ProcessedPayment payment, CancellationToken ct = default);

    Task<ProcessedPayment?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default);
}
