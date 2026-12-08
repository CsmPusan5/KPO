namespace FileStoringService.UseCases.Dtos;

public sealed record AssignmentDto(
    Guid Id,
    string Code,
    string Title,
    DateTime CreatedAtUtc);