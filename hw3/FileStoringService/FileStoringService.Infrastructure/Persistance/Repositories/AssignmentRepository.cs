using FileStoringService.Entity.Abstractions;
using FileStoringService.Entity.Models;
using FileStoringService.Entity.ValueObjects;
using FileStoringService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FileStoringService.Infrastructure.Persistence.Repositories;

internal sealed class AssignmentRepository : IAssignmentRepository
{
    private readonly FileStoringDbContext _db;
    public AssignmentRepository(FileStoringDbContext db) => _db = db;

    public Task<Assignment?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Assignments.FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct = default) =>
        _db.Assignments.AnyAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Assignment>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Assignments
            .OrderBy(a => a.Code)
            .AsNoTracking()
            .ToListAsync(ct);

    public Task<Assignment?> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = AssignmentCode.Create(code);
        return _db.Assignments.FirstOrDefaultAsync(a => a.Code == normalized, ct);
    }

    public async Task AddAsync(Assignment assignment, CancellationToken ct = default) =>
        await _db.Assignments.AddAsync(assignment, ct);
}