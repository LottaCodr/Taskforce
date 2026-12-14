namespace TaskForge.Application.Common.Abstractions;

/// <summary>Resolves the authenticated user from the current HTTP context.</summary>
public interface ICurrentUserService
{
    bool IsAuthenticated { get; }

    int UserId { get; }

    string Email { get; }

    string DisplayName { get; }
}
