namespace Gateway.Entity.Dtos.Store;

// Ответ Store: задание.
public sealed record StoreAssignmentDto(
    Guid Id,
    string Code,
    string Title,
    DateTime CreatedAtUtc);