namespace TaskForge.Application.Common.Abstractions;

public interface ITokenService
{
    TokenResult GenerateToken(int userId, string email, string displayName);
}

public record TokenResult(string Token, DateTime ExpiresAt);
