using System.Security.Cryptography;
using System.Text;

namespace TaskForge.Domain.Users;

/// <summary>
/// An opaque, rotating credential that vouches for a user between access-token
/// refreshes. Only the SHA-256 hash is stored; the raw token exists solely in
/// the client. Rotation revokes the presented token and issues a successor,
/// so a leaked token stops working at the next refresh.
/// </summary>
public class RefreshToken
{
    /// <summary>Refresh tokens live 7 days unless revoked earlier.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public int Id { get; set; }

    public int UserId { get; set; }

    public string TokenHash { get; set; } = default!;

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    /// <summary>Hash of the successor token issued by rotation, for auditing.</summary>
    public string? ReplacedByHash { get; set; }

    public bool IsActive(DateTime now) => RevokedAt == null && now < ExpiresAt;

    public void Revoke(DateTime at, string? replacedByHash = null)
    {
        RevokedAt ??= at;
        ReplacedByHash = replacedByHash;
    }

    /// <summary>Storage form of a presented token: lowercase hex SHA-256.</summary>
    public static string Hash(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));

        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
