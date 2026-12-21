using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

public interface IOutboxRepository
{
    Task AddAsync(OutboxMessage message, CancellationToken ct = default);
}
