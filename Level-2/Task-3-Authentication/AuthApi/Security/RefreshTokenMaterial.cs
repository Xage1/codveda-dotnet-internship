using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace AuthApi.Security;

// Store only Digest in persistence; return Raw only to the authenticated client.
public sealed record RefreshTokenMaterial(string Raw, string Digest)
{
    public static RefreshTokenMaterial Create()
    {
        var raw = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        return new(raw, ComputeDigest(raw));
    }

    public static string ComputeDigest(string raw)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(raw);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    }
}
