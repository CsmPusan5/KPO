namespace FileStoringService.Entity.Exceptions;

/// <summary>
/// Нарушение инвариантов предметной области (некорректные входные данные и т.п.).
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception inner) : base(message, inner) { }
}
