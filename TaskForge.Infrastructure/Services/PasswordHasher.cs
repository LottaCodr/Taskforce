using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using TaskForge.Application.Common.Abstractions;

namespace TaskForge.Infrastructure.Services;

/// <summary>
/// PBKDF2-HMAC-SHA256 password hashing with a per-password salt and a
/// constant-time comparison. No password is ever logged, returned, or stored
/// in clear text.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;
    private const KeyDerivationPrf Prf = KeyDerivationPrf.HMACSHA256;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);

        var hash = KeyDerivation.Pbkdf2(password, salt, Prf, Iterations, KeySize);

        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string hash)
    {
        var parts = hash.Split(':');

        if (parts.Length != 2)
        {
            return false;
        }

        var salt = Convert.FromBase64String(parts[0]);
        var expected = Convert.FromBase64String(parts[1]);

        var actual = KeyDerivation.Pbkdf2(password, salt, Prf, Iterations, expected.Length);

        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
