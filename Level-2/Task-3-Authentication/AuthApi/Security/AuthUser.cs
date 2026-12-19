namespace AuthApi.Security;

// External identities are keyed by validated issuer and subject, never email.
public sealed class AuthUser
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string NormalizedEmail { get; init; }
    public string? PasswordHash { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string Role { get; set; } = "User";
    public string Subject => Id.ToString("D");

    public IEnumerable<string> Roles => Role switch
    {
        "Admin" => new[] { "Admin", "User" },
        "User" => new[] { "User" },
        _ => Array.Empty<string>()
    };

    public IEnumerable<string> Permissions => Role == "Admin"
        ? new[] { "reports.read" }
        : Array.Empty<string>();
}

public sealed class ExternalIdentity
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public required string Issuer { get; init; }
    public required string Subject { get; init; }
}
