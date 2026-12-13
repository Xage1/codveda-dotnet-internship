namespace AuthApi.Security;

// Persistence must enforce a unique digest and serialize rotation per family.
// Never persist the raw bearer credential.
public sealed class RefreshSession
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid FamilyId { get; init; }
    public required string Subject { get; init; }
    public required string Digest { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset? ConsumedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsActive(DateTimeOffset now) =>
        ConsumedAt is null && RevokedAt is null && now < ExpiresAt;

    public void Consume(DateTimeOffset now)
    {
        if (!IsActive(now))
            throw new InvalidOperationException("Refresh session is not active.");
        ConsumedAt = now;
    }

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
