namespace FileStoringService.Entity.Exceptions;

/// <summary>
/// Сущность не найдена. Web-слой обычно маппит это в 404.
/// </summary>
public sealed class EntityNotFoundException : DomainException
{
    public EntityNotFoundException(string entityName, object key)
        : base($"{entityName} with key '{key}' was not found.") { }
}