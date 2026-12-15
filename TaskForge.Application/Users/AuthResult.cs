namespace TaskForge.Application.Users;

public sealed record AuthResult(
    int UserId,
    string Email,
    string DisplayName,
    string Token,
    DateTime ExpiresAt,
    string RefreshToken);
