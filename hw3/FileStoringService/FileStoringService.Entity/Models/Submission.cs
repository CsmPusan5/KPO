using FileStoringService.Entity.Exceptions;
using FileStoringService.Entity.ValueObjects;

namespace FileStoringService.Entity.Models;

public sealed class Submission
{
    public Guid Id { get; private set; }
    public Guid AssignmentId { get; private set; }
    public Guid ArtifactId { get; private set; }
    public StudentId StudentId { get; private set; } = null!;
    public StudentName StudentName { get; private set; } = null!;
    public DateTime SubmittedAtUtc { get; private set; }

    private Submission() { }

    public Submission(
        Guid assignmentId,
        Guid artifactId,
        StudentId studentId,
        StudentName studentName)
    {
        if (assignmentId == Guid.Empty)
            throw new DomainException("AssignmentId is required.");
        if (artifactId == Guid.Empty)
            throw new DomainException("ArtifactId is required.");

        Id = Guid.NewGuid();
        AssignmentId = assignmentId;
        ArtifactId = artifactId;
        StudentId = studentId ?? throw new DomainException("StudentId is required.");
        StudentName = studentName ?? throw new DomainException("StudentName is required.");
        SubmittedAtUtc = DateTime.UtcNow;
    }
}