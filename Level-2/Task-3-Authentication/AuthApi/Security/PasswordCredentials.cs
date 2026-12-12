using Microsoft.AspNetCore.Identity;

namespace AuthApi.Security;

// Use the framework's versioned PBKDF2 format, including random salt.
// Callers must persist a replacement hash when verification requests rehashing.
public sealed class PasswordCredentials
{
    private readonly PasswordHasher<string> hasher = new();

    public string Hash(string subject, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        if (password.Length is < 12 or > 256)
            throw new ArgumentException("Password must contain 12–256 characters.", nameof(password));
        return hasher.HashPassword(subject, password);
    }

    public PasswordVerificationResult Verify(string subject, string? storedHash, string? password)
    {
        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(storedHash)
            || string.IsNullOrEmpty(password) || password.Length > 256)
            return PasswordVerificationResult.Failed;
        try
        {
            return hasher.VerifyHashedPassword(subject, storedHash, password);
        }
        catch (FormatException)
        {
            return PasswordVerificationResult.Failed;
        }
    }
}
