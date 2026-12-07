namespace FileStoringService.UseCases.Exceptions;

/// <summary>
/// Техническое превышение лимита на стороне хранилища. UseCase конвертирует
/// в доменный <see cref="Entity.Exceptions.DomainException"/>, чтобы Web вернул 413.
/// </summary>
public sealed class StorageLimitExceededException : Exception
{
    public long LimitBytes { get; }

    public StorageLimitExceededException(long limitBytes)
        : base($"Uploaded content exceeds the limit of {limitBytes} bytes.")
    {
        LimitBytes = limitBytes;
    }
}