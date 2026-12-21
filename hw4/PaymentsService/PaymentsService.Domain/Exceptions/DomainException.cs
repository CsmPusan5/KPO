namespace PaymentsService.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

public sealed class AccountAlreadyExistsException : DomainException
{
    public AccountAlreadyExistsException(Guid userId)
        : base($"Account for user {userId} already exists.") { }
}

public sealed class AccountNotFoundException : DomainException
{
    public AccountNotFoundException(Guid userId)
        : base($"Account for user {userId} was not found.") { }
}
