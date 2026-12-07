using FileStoringService.Entity.Models;

namespace FileStoringService.Entity.Abstractions;

public interface IAssignmentRepository
{
    Task<Assignment?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Assignment>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Поиск задания по коду (нормализованному: "HW-1", "DZ-2").</summary>
    Task<Assignment?> GetByCodeAsync(string code, CancellationToken ct = default);

    Task AddAsync(Assignment assignment, CancellationToken ct = default);
}