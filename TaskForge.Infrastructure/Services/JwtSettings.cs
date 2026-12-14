namespace TaskForge.Infrastructure.Services;

public sealed class JwtSettings
{
    public string Issuer { get; set; } = "TaskForge";

    public string Audience { get; set; } = "TaskForge";

    /// <summary>Must be at least 32 bytes for HMAC-SHA256.</summary>
    public string Key { get; set; } = "taskforge-dev-key-please-change-me-0123456789";

    public int ExpiresInMinutes { get; set; } = 60;
}
