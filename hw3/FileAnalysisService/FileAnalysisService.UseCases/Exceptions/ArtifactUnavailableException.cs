namespace FileAnalysisService.UseCases.Exceptions;

public sealed class ArtifactUnavailableException : Exception
{
    public bool IsNotFound { get; }

    public ArtifactUnavailableException(Guid artifactId, string message, bool isNotFound)
        : base(message)
    {
        IsNotFound = isNotFound;
    }
}