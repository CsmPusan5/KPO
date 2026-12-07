using FileStoringService.Entity.Abstractions;
using FileStoringService.Entity.Exceptions;
using FileStoringService.Entity.Models;
using FileStoringService.Entity.ValueObjects;
using FileStoringService.UseCases.Abstractions;
using FileStoringService.UseCases.Dtos;
using FileStoringService.UseCases.Exceptions;

namespace FileStoringService.UseCases.Submissions;

public sealed class CreateSubmissionUseCase
{
    private readonly IAssignmentRepository _assignments;
    private readonly IArtifactRepository _artifacts;
    private readonly ISubmissionRepository _submissions;
    private readonly IUnitOfWork _uow;
    private readonly IFileStorage _storage;

    public CreateSubmissionUseCase(
        IAssignmentRepository assignments,
        IArtifactRepository artifacts,
        ISubmissionRepository submissions,
        IUnitOfWork uow,
        IFileStorage storage)
    {
        _assignments = assignments;
        _artifacts = artifacts;
        _submissions = submissions;
        _uow = uow;
        _storage = storage;
    }

    public async Task<CreateSubmissionResult> ExecuteAsync(
        CreateSubmissionCommand cmd, CancellationToken ct)
    {
        // 1) Валидация метаданных через VO — бросит DomainException -> 400.
        var studentId   = StudentId.Create(cmd.StudentId);
        var studentName = StudentName.Create(cmd.StudentName);
        var fileName    = FileName.Create(cmd.OriginalFileName);
        var contentType = ContentType.Create(cmd.ContentType);

        // 2) Существование задания.
        var assignment = await _assignments.GetByIdAsync(cmd.AssignmentId, ct);
        if (assignment is null)
            throw new EntityNotFoundException(nameof(Assignment), cmd.AssignmentId);

        // 3) Запись физического файла. Лимит — доменный FileSize.MaxBytes.
        StoredFile stored;
        try
        {
            stored = await _storage.SaveAsync(cmd.Content, FileSize.MaxBytes, ct);
        }
        catch (StorageLimitExceededException ex)
        {
            // Техническое исключение -> доменное (Web отобразит в 413).
            throw new DomainException(ex.Message, ex);
        }

        if (stored.SizeBytes <= 0)
        {
            await _storage.DeleteAsync(stored.StorageKey, CancellationToken.None);
            throw new DomainException("Uploaded file is empty.");
        }

        // 4) Атомарное сохранение Artifact + Submission в одной транзакции.
        try
        {
            var artifact = new Artifact(
                fileName, contentType, stored.SizeBytes, stored.StorageKey, stored.Sha256);

            var submission = new Submission(
                assignment.Id, artifact.Id, studentId, studentName);

            await _artifacts.AddAsync(artifact, ct);
            await _submissions.AddAsync(submission, ct);
            await _uow.SaveChangesAsync(ct);   // EF завернёт оба INSERT в одну транзакцию

            return new CreateSubmissionResult(
                submission.Id, artifact.Id, submission.SubmittedAtUtc);
        }
        catch
        {
            // БД упала — убираем уже записанный файл.
            await _storage.DeleteAsync(stored.StorageKey, CancellationToken.None);
            throw;
        }
    }
}