namespace TaskForge.Application.Common.Exceptions;

/// <summary>
/// The caller is authenticated but is not allowed to perform the operation.
/// Distinct from authorization-by-role: this is a domain-level permission.
/// </summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message)
        : base(message)
    {
    }
}
