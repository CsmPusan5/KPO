using Gateway.Entity.Abstractions;
using Gateway.Entity.Dtos.Store;
using Gateway.UseCases.Dtos;

namespace Gateway.UseCases.Assignments;

public sealed class CreateAssignmentUseCase
{
    private readonly IStoreClient _store;

    public CreateAssignmentUseCase(IStoreClient store) => _store = store;

    public Task<StoreAssignmentDto> ExecuteAsync(
        CreateAssignmentCommand cmd, CancellationToken ct) =>
        _store.CreateAssignmentAsync(cmd.Code, cmd.Title, ct);
}