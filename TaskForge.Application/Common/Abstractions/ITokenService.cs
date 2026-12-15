namespace TaskForge.Application.Common.Abstractions;

public interface ITokenService
{
    TokenResult GenerateToken(int userId, string email, string displayName);

    /// <summary>Creates a high-entropy opaque refresh token (raw client value).</summary>
    string GenerateRefreshToken();
}

public record TokenResult(string Token, DateTime ExpiresAt);
