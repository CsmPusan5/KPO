using FileStoringService.Entity.ValueObjects;

namespace FileStoringService.Entity.Models;

public sealed class Assignment
{
    public Guid Id { get; private set; }
    public AssignmentCode Code { get; private set; } = null!;
    public AssignmentTitle Title { get; private set; } = null!;
    public DateTime CreatedAtUtc { get; private set; }

    private Assignment() { }

    public Assignment(AssignmentCode code, AssignmentTitle title)
    {
        Id = Guid.NewGuid();
        Code = code;
        Title = title;
        CreatedAtUtc = DateTime.UtcNow;
    }
}