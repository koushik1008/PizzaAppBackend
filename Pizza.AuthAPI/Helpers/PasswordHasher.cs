using System.Security.Cryptography;

namespace PizzaApp.AuthAPI.Helpers;

public static class PasswordHasher
{
    // PBKDF2 parameters are stored with each hash so future parameter changes remain verifiable.
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    public static string Hash(string password)
    {
        // A unique random salt prevents identical passwords from producing identical hashes.
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public static bool Verify(string password, string storedHash)
    {
        // Invalid or legacy values fail verification instead of throwing during login.
        if (storedHash.StartsWith("PBKDF2$", StringComparison.OrdinalIgnoreCase))
        {
            return VerifyDollarSeparatedHash(password, storedHash);
        }

        var parts = storedHash.Split('.', 3);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[1]);
            var expectedKey = Convert.FromBase64String(parts[2]);
            var actualKey = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expectedKey.Length);
            return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool VerifyDollarSeparatedHash(string password, string storedHash)
    {
        var parts = storedHash.Split('$', 5);
        if (parts.Length != 5 ||
            !parts[0].Equals("PBKDF2", StringComparison.OrdinalIgnoreCase) ||
            !parts[1].Equals("SHA256", StringComparison.OrdinalIgnoreCase) ||
            !int.TryParse(parts[2], out var iterations))
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[3]);
            var expectedKey = Convert.FromBase64String(parts[4]);
            var actualKey = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expectedKey.Length);
            return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}