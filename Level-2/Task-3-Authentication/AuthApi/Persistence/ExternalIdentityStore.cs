using AuthApi.Security;
using Npgsql;

namespace AuthApi.Persistence;

// Only call with issuer and subject from a successfully validated OIDC principal.
public sealed class ExternalIdentityStore(NpgsqlDataSource source)
{
    public async Task<AuthUser?> FindAsync(string issuer, string subject, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(subject)
            || issuer.Length > 2048 || subject.Length > 255) return null;
        await using var command = source.CreateCommand(
            "SELECT u.id,u.normalized_email,u.is_enabled,u.role FROM auth_external_identities e JOIN auth_users u ON u.id=e.user_id WHERE e.issuer=$1 AND e.subject=$2 AND u.is_enabled");
        command.Parameters.AddWithValue(issuer);
        command.Parameters.AddWithValue(subject);
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new AuthUser { Id = reader.GetGuid(0), NormalizedEmail = reader.GetString(1),
            IsEnabled = reader.GetBoolean(2), Role = reader.GetString(3) };
    }
}
