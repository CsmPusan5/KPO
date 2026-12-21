using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

public interface IInboxRepository
{
    Task AddAsync(InboxMessage message, CancellationToken ct = default);

    Task<bool> ExistsAsync(Guid messageId, CancellationToken ct = default);
}
