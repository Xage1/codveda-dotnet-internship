using AuthApi.Security;
using Npgsql;

namespace AuthApi.Persistence;

public sealed class UserStore(NpgsqlDataSource source)
{
    public async Task<AuthUser?> FindAsync(string email, CancellationToken ct)
    {
        await using var command = source.CreateCommand(
            "SELECT id, normalized_email, password_hash, is_enabled, role FROM auth_users WHERE normalized_email = $1");
        command.Parameters.AddWithValue(email);
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new AuthUser
        {
            Id = reader.GetGuid(0), NormalizedEmail = reader.GetString(1),
            PasswordHash = reader.IsDBNull(2) ? null : reader.GetString(2),
            IsEnabled = reader.GetBoolean(3), Role = reader.GetString(4)
        };
    }

    public async Task<bool> RegisterAsync(AuthUser user, CancellationToken ct)
    {
        if (user.PasswordHash is null) throw new ArgumentException("Password hash required.");
        await using var command = source.CreateCommand(
            "INSERT INTO auth_users(id, normalized_email, password_hash) VALUES ($1, $2, $3) ON CONFLICT (normalized_email) DO NOTHING");
        command.Parameters.AddWithValue(user.Id);
        command.Parameters.AddWithValue(user.NormalizedEmail);
        command.Parameters.AddWithValue(user.PasswordHash);
        return await command.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task<bool> RehashAsync(Guid id, string oldHash, string newHash, CancellationToken ct)
    {
        await using var command = source.CreateCommand(
            "UPDATE auth_users SET password_hash = $1 WHERE id = $2 AND password_hash = $3 AND is_enabled");
        command.Parameters.AddWithValue(newHash);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(oldHash);
        return await command.ExecuteNonQueryAsync(ct) == 1;
    }
}
