using FileStoringService.Entity.Abstractions;
using FileStoringService.UseCases.Dtos;

namespace FileStoringService.UseCases.Assignments;

public sealed class ListAssignmentsUseCase
{
    private readonly IAssignmentRepository _assignments;

    public ListAssignmentsUseCase(IAssignmentRepository assignments)
    {
        _assignments = assignments;
    }

    public async Task<IReadOnlyList<AssignmentDto>> ExecuteAsync(CancellationToken ct)
    {
        var items = await _assignments.GetAllAsync(ct);
        return items
            .Select(a => new AssignmentDto(a.Id, a.Code.Value, a.Title.Value, a.CreatedAtUtc))
            .ToList();
    }
}