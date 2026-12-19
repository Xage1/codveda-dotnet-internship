using AuthApi.Security;
using Npgsql;

namespace AuthApi.Persistence;

public sealed record RefreshGrant(AuthUser User, string Token);

public sealed class RefreshStore(NpgsqlDataSource source, TimeProvider clock)
{
    public async Task<string?> CreateAsync(Guid userId, CancellationToken ct)
    {
        var material = RefreshTokenMaterial.Create();
        var family = Guid.NewGuid();
        var expiry = clock.GetUtcNow().AddDays(7);
        await using var connection = await source.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        await using var insert = new NpgsqlCommand(
            "INSERT INTO auth_refresh_families(id,user_id,expires_at) SELECT $1,id,$2 FROM auth_users WHERE id=$3 AND is_enabled",
            connection, tx);
        insert.Parameters.AddWithValue(family);
        insert.Parameters.AddWithValue(expiry);
        insert.Parameters.AddWithValue(userId);
        if (await insert.ExecuteNonQueryAsync(ct) != 1) return null;
        await InsertSessionAsync(connection, tx, family, material.Digest, expiry, ct);
        await tx.CommitAsync(ct);
        return material.Raw;
    }

    public async Task<RefreshGrant?> RotateAsync(string? raw, CancellationToken ct)
    {
        if (raw is null || raw.Length != 43 || string.IsNullOrWhiteSpace(raw)) return null;
        var digest = RefreshTokenMaterial.ComputeDigest(raw);
        await using var connection = await source.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        // Lock the family before reading session state; a concurrent replay sees the committed consumption.
        await using var familyQuery = new NpgsqlCommand(
            "SELECT f.id,f.expires_at,f.revoked_at,u.id,u.normalized_email,u.is_enabled,u.role FROM auth_refresh_families f JOIN auth_users u ON u.id=f.user_id WHERE f.id=(SELECT family_id FROM auth_refresh_sessions WHERE digest=$1) FOR UPDATE OF f",
            connection, tx);
        familyQuery.Parameters.AddWithValue(digest);
        Guid family;
        DateTimeOffset expiry;
        AuthUser user;
        await using (var reader = await familyQuery.ExecuteReaderAsync(ct))
        {
            if (!await reader.ReadAsync(ct) || !reader.IsDBNull(2)) return null;
            family = reader.GetGuid(0);
            expiry = reader.GetFieldValue<DateTimeOffset>(1);
            user = new AuthUser { Id=reader.GetGuid(3), NormalizedEmail=reader.GetString(4),
                IsEnabled=reader.GetBoolean(5), Role=reader.GetString(6) };
        }
        var now = clock.GetUtcNow();
        if (expiry <= now || !user.IsEnabled) return null;
        await using var sessionQuery = new NpgsqlCommand(
            "SELECT consumed_at,revoked_at,expires_at FROM auth_refresh_sessions WHERE digest=$1 AND family_id=$2",
            connection, tx);
        sessionQuery.Parameters.AddWithValue(digest);
        sessionQuery.Parameters.AddWithValue(family);
        bool replay;
        bool inactive;
        await using (var reader = await sessionQuery.ExecuteReaderAsync(ct))
        {
            if (!await reader.ReadAsync(ct)) return null;
            replay = !reader.IsDBNull(0);
            inactive = !reader.IsDBNull(1) || reader.GetFieldValue<DateTimeOffset>(2) <= now;
        }
        if (replay)
        {
            await using var revoke = new NpgsqlCommand(
                "UPDATE auth_refresh_families SET revoked_at=$1 WHERE id=$2", connection, tx);
            revoke.Parameters.AddWithValue(now);
            revoke.Parameters.AddWithValue(family);
            await revoke.ExecuteNonQueryAsync(ct);
            await tx.CommitAsync(ct);
            return null;
        }
        if (inactive) return null;
        await using var consume = new NpgsqlCommand(
            "UPDATE auth_refresh_sessions SET consumed_at=$1 WHERE digest=$2 AND consumed_at IS NULL", connection, tx);
        consume.Parameters.AddWithValue(now);
        consume.Parameters.AddWithValue(digest);
        if (await consume.ExecuteNonQueryAsync(ct) != 1) return null;
        var next = RefreshTokenMaterial.Create();
        await InsertSessionAsync(connection, tx, family, next.Digest, expiry, ct);
        await tx.CommitAsync(ct);
        return new RefreshGrant(user, next.Raw);
    }

    private static async Task InsertSessionAsync(NpgsqlConnection connection, NpgsqlTransaction tx,
        Guid family, string digest, DateTimeOffset expiry, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO auth_refresh_sessions(id,family_id,digest,expires_at) VALUES ($1,$2,$3,$4)", connection, tx);
        command.Parameters.AddWithValue(Guid.NewGuid());
        command.Parameters.AddWithValue(family);
        command.Parameters.AddWithValue(digest);
        command.Parameters.AddWithValue(expiry);
        await command.ExecuteNonQueryAsync(ct);
    }
}
