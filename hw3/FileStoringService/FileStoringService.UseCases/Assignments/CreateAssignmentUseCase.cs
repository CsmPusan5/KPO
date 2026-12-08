using FileStoringService.Entity.Abstractions;
using FileStoringService.Entity.Models;
using FileStoringService.Entity.ValueObjects;
using FileStoringService.UseCases.Dtos;

namespace FileStoringService.UseCases.Assignments;

public sealed class CreateAssignmentUseCase
{
    private readonly IAssignmentRepository _assignments;
    private readonly IUnitOfWork _uow;

    public CreateAssignmentUseCase(IAssignmentRepository assignments, IUnitOfWork uow)
    {
        _assignments = assignments;
        _uow = uow;
    }

    public async Task<AssignmentDto> ExecuteAsync(CreateAssignmentCommand cmd, CancellationToken ct)
    {
        var code = AssignmentCode.Create(cmd.Code);
        var title = AssignmentTitle.Create(cmd.Title);

        var assignment = new Assignment(code, title);
        await _assignments.AddAsync(assignment, ct);
        await _uow.SaveChangesAsync(ct);

        return new AssignmentDto(
            assignment.Id,
            assignment.Code.Value,
            assignment.Title.Value,
            assignment.CreatedAtUtc);
    }
}