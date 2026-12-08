using Gateway.Entity.Dtos.Store;

namespace Gateway.Entity.Abstractions;

public interface IStoreClient
{
    Task<StoreAssignmentDto> CreateAssignmentAsync(
        string code, string title, CancellationToken ct = default);

    Task<StoreAssignmentDto> GetAssignmentAsync(
        Guid assignmentId, CancellationToken ct = default);

    Task<StoreSubmissionDto> CreateSubmissionAsync(
        Stream file,
        string fileName,
        string? contentType,
        Guid assignmentId,
        string studentId,
        string studentName,
        CancellationToken ct = default);

    Task<StoreSubmissionDto> GetSubmissionAsync(
        Guid submissionId, CancellationToken ct = default);

    Task<IReadOnlyList<StoreSubmissionDto>> GetSubmissionsByAssignmentAsync(
        Guid assignmentId, CancellationToken ct = default);

    Task<StoreArtifactStream> DownloadArtifactAsync(
        Guid artifactId, CancellationToken ct = default);
}