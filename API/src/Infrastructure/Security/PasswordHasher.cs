using Microsoft.AspNetCore.Identity;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Infrastructure.Security;

/// <summary>
/// PBKDF2 password hashing via ASP.NET Core Identity's hasher. Also verifies bcrypt hashes
/// (<c>$2y$</c> / <c>$2a$</c> / <c>$2b$</c>) carried over from the PHP site, so migrated staff and
/// customers keep their passwords; those hashes report <see cref="NeedsRehash"/> so the login
/// handlers replace them with PBKDF2 on the first successful sign-in.
/// </summary>
public class PasswordHasher : IPasswordHasher
{
    private static readonly object Marker = new();
    private readonly PasswordHasher<object> _inner = new();

    public string Hash(string password) => _inner.HashPassword(Marker, password);

    public bool Verify(string hashedPassword, string providedPassword)
    {
        if (string.IsNullOrEmpty(hashedPassword)) return false;
        if (IsBcrypt(hashedPassword))
        {
            try { return BCrypt.Net.BCrypt.Verify(providedPassword, hashedPassword); }
            catch (BCrypt.Net.SaltParseException) { return false; }
        }
        try
        {
            return _inner.VerifyHashedPassword(Marker, hashedPassword, providedPassword) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public bool NeedsRehash(string hashedPassword) => IsBcrypt(hashedPassword);

    private static bool IsBcrypt(string hash) =>
        hash.Length == 60 && (hash.StartsWith("$2y$") || hash.StartsWith("$2a$") || hash.StartsWith("$2b$"));
}
