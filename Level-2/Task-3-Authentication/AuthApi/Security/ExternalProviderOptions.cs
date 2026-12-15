namespace AuthApi.Security;

// Disabled providers require no credentials. Enabled providers fail closed.
public sealed class ExternalProviderOptions
{
    public bool Enabled { get; set; }
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string TenantId { get; set; } = "";

    public string GetAuthority(string provider)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(ClientId) ||
            string.IsNullOrWhiteSpace(ClientSecret))
            throw new InvalidOperationException($"Configure credentials for enabled provider {provider}.");

        return provider switch
        {
            "Google" => "https://accounts.google.com",
            "Microsoft" when Guid.TryParse(TenantId, out var tenant) && tenant != Guid.Empty
                => $"https://login.microsoftonline.com/{tenant:D}/v2.0",
            "Microsoft" => throw new InvalidOperationException("Configure a specific Microsoft tenant GUID."),
            _ => throw new ArgumentOutOfRangeException(nameof(provider))
        };
    }
}
