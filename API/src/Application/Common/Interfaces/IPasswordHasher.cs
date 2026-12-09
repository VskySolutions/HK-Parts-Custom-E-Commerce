namespace HKPartsEcommerce.Application.Common.Interfaces;

/// <summary>Hashes and verifies user passwords.</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string hashedPassword, string providedPassword);

    /// <summary>True when the stored hash uses a legacy format (e.g. bcrypt migrated from PHP) and
    /// should be replaced with <see cref="Hash"/> after a successful sign-in.</summary>
    bool NeedsRehash(string hashedPassword) => false;
}
