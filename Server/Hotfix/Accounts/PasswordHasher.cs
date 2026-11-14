using System.Security.Cryptography;
using Entity.Accounts;

namespace Hotfix.Accounts;

public static class PasswordHasher
{
    private const int Iterations = 600000;
    private const int SaltLength = 16;
    private const int HashLength = 32;

    public static void SetPassword(AccountDocument account, string password)
    {
        account.PasswordSalt = RandomNumberGenerator.GetBytes(SaltLength);
        account.PasswordIterations = Iterations;
        account.PasswordHash = Rfc2898DeriveBytes.Pbkdf2(password, account.PasswordSalt, Iterations,
            HashAlgorithmName.SHA256, HashLength);
    }

    public static bool Verify(AccountDocument account, string password)
    {
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, account.PasswordSalt, account.PasswordIterations,
            HashAlgorithmName.SHA256, HashLength);
        return CryptographicOperations.FixedTimeEquals(hash, account.PasswordHash);
    }
}
