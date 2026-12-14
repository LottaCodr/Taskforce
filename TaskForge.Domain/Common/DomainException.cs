namespace TaskForge.Domain.Common;

/// <summary>
/// Thrown when a business rule is violated. The API layer maps this to
/// HTTP 422 Unprocessable Entity.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
