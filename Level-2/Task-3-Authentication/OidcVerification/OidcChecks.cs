using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

internal static class OidcChecks
{
    private const string Tenant = "11111111-1111-1111-1111-111111111111";
    private const string Subject = "oidc-harness-subject";

    public static async Task Main()
    {
        // Refuse to use an existing development or production database.
        Check(Environment.GetEnvironmentVariable("PGHOST") == "127.0.0.1" &&
              Environment.GetEnvironmentVariable("PGPORT") == "55439" &&
              Environment.GetEnvironmentVariable("PGDATABASE") == "auth_ci", "isolated CI database required");
        var connectionString = new NpgsqlConnectionStringBuilder
        {
            Host = "127.0.0.1", Port = 55439, Database = "auth_ci",
            Username = Environment.GetEnvironmentVariable("PGUSER"),
            Password = Environment.GetEnvironmentVariable("PGPASSWORD")
        }.ConnectionString;
        Environment.SetEnvironmentVariable("ConnectionStrings__Auth", connectionString);
        Environment.SetEnvironmentVariable("Jwt__Issuer", "oidc-ci");
        Environment.SetEnvironmentVariable("Jwt__Audience", "oidc-ci");
        Environment.SetEnvironmentVariable("Jwt__SigningKey", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
        using var google = new SimulatedProvider("https://accounts.google.com", "google-ci", "User");
        using var microsoft = new SimulatedProvider($"https://login.microsoftonline.com/{Tenant}/v2.0", "microsoft-ci", "Admin");
        foreach (var (name, provider) in new[] { ("Google", google), ("Microsoft", microsoft) })
        {
            Environment.SetEnvironmentVariable($"ExternalProviders__{name}__Enabled", "true");
            Environment.SetEnvironmentVariable($"ExternalProviders__{name}__ClientId", provider.ClientId);
            Environment.SetEnvironmentVariable($"ExternalProviders__{name}__ClientSecret", "mock-only-not-real");
        }
        Environment.SetEnvironmentVariable("ExternalProviders__Microsoft__TenantId", Tenant);

        await using var dataSource = NpgsqlDataSource.Create(connectionString);
        await Seed(dataSource, google.Issuer, "Admin");
        await Seed(dataSource, microsoft.Issuer, "User");

        // CI invokes this harness from AuthApi; provide the test host content root explicitly.
        var contentRoot = Directory.GetCurrentDirectory();
        Check(File.Exists(Path.Combine(contentRoot, "AuthApi.csproj")), "run from AuthApi project directory");
        Environment.SetEnvironmentVariable("ASPNETCORE_TEST_CONTENTROOT_AUTHAPI", contentRoot);
        using var factory = new WebApplicationFactory<global::Program>();
        using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseContentRoot(contentRoot);
            builder.ConfigureTestServices(services =>
            {
                // Replace only the test host's provider backchannel and metadata.
                // Production configuration and cryptographic OIDC validation stay active.
                services.PostConfigure<OpenIdConnectOptions>("Google", google.Configure);
                services.PostConfigure<OpenIdConnectOptions>("Microsoft", microsoft.Configure);
            });
        });
        using var client = host.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        await LoginAndVerify(client, "Google", google, HttpStatusCode.OK);
        await LoginAndVerify(client, "Microsoft", microsoft, HttpStatusCode.Forbidden);

        // A correctly signed token for an unprovisioned identity must still fail.
        google.Subject = "not-linked";
        using var rejection = await Callback(client, "Google", google);
        Check(rejection.StatusCode == HttpStatusCode.Unauthorized, "unprovisioned external identity rejected");
        using var emptyCompletion = await client.GetAsync("/api/auth/external/complete");
        Check(emptyCompletion.StatusCode == HttpStatusCode.Unauthorized, "one-use external completion session");
        Console.WriteLine("PASS unprovisioned identity and absent external session rejected");
    }

    private static async Task Seed(NpgsqlDataSource dataSource, string issuer, string role)
    {
        var userId = Guid.NewGuid();
        await using var userCommand = dataSource.CreateCommand(
            "INSERT INTO auth_users(id,normalized_email,role) VALUES($1,$2,$3)");
        userCommand.Parameters.AddWithValue(userId);
        userCommand.Parameters.AddWithValue($"{userId:N}@EXAMPLE.INVALID");
        userCommand.Parameters.AddWithValue(role);
        await userCommand.ExecuteNonQueryAsync();
        await using var identityCommand = dataSource.CreateCommand(
            "INSERT INTO auth_external_identities(id,user_id,issuer,subject) VALUES($1,$2,$3,$4)");
        identityCommand.Parameters.AddWithValue(Guid.NewGuid());
        identityCommand.Parameters.AddWithValue(userId);
        identityCommand.Parameters.AddWithValue(issuer);
        identityCommand.Parameters.AddWithValue(Subject);
        await identityCommand.ExecuteNonQueryAsync();
    }

    private static async Task<HttpResponseMessage> Callback(HttpClient client, string providerName, SimulatedProvider provider)
    {
        using var challenge = await client.GetAsync($"/api/auth/external/{providerName}");
        Check(challenge.StatusCode == HttpStatusCode.Redirect, $"{providerName} OIDC challenge");
        var location = challenge.Headers.Location ?? throw new InvalidOperationException("Missing redirect");
        Check(location.IsAbsoluteUri && location.GetLeftPart(UriPartial.Path) == provider.AuthorizationEndpoint,
            $"{providerName} authority configured");
        var query = QueryHelpers.ParseQuery(location.Query);
        Check(query["response_type"] == "code" && query["code_challenge_method"] == "S256", $"{providerName} authorization code with PKCE");
        provider.Nonce = query["nonce"].ToString();
        provider.Challenge = query["code_challenge"].ToString();
        Check(provider.Nonce.Length > 0 && provider.Challenge.Length > 0 && query["state"].Count == 1, "nonce, state and challenge present");
        // Emulate the provider's browser redirect; no network request to the provider.
        return await client.GetAsync(QueryHelpers.AddQueryString($"/signin-{providerName.ToLowerInvariant()}",
            new Dictionary<string, string?> { ["code"] = "mock-code", ["state"] = query["state"].ToString() }));
    }

    private static async Task LoginAndVerify(HttpClient client, string name, SimulatedProvider provider, HttpStatusCode adminStatus)
    {
        using var callback = await Callback(client, name, provider);
        Check(callback.StatusCode == HttpStatusCode.Redirect, $"{name} valid signed callback (status {(int)callback.StatusCode})");
        Check(provider.PkceVerified, $"{name} token exchange verified the original PKCE challenge");
        var location = callback.Headers.Location ?? throw new InvalidOperationException("Missing completion redirect");
        Check(new Uri(client.BaseAddress!, location).AbsolutePath == "/api/auth/external/complete", "completion redirect");
        using var completion = await client.GetAsync("/api/auth/external/complete");
        Check(completion.StatusCode == HttpStatusCode.OK, $"{name} issued local tokens");
        using var tokens = JsonDocument.Parse(await completion.Content.ReadAsStringAsync());
        var access = tokens.RootElement.GetProperty("accessToken").GetString();
        Check(!string.IsNullOrWhiteSpace(access) && !string.IsNullOrWhiteSpace(tokens.RootElement.GetProperty("refreshToken").GetString()), "tokens present");
        using var me = await Bearer(client, "/api/me", access!);
        using var admin = await Bearer(client, "/api/admin", access!);
        using var reports = await Bearer(client, "/api/reports", access!);
        Check(me.StatusCode == HttpStatusCode.OK && admin.StatusCode == adminStatus && reports.StatusCode == adminStatus,
            $"{name} local DB role/permission, not incoming provider role");
        Console.WriteLine($"PASS {name} simulated signed OIDC callback, PKCE, local token and role/permission authorization");
    }

    private static async Task<HttpResponseMessage> Bearer(HttpClient client, string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class SimulatedProvider : HttpMessageHandler
    {
        private readonly RSA rsa = RSA.Create(2048);
        private readonly string incomingRole;
        public string Issuer { get; }
        public string ClientId { get; }
        public string Subject { get; set; } = OidcChecks.Subject;
        public string Nonce { get; set; } = "";
        public string Challenge { get; set; } = "";
        public bool PkceVerified { get; private set; }
        public string AuthorizationEndpoint => $"{Issuer}/mock-authorize";
        private string TokenEndpoint => $"{Issuer}/mock-token";
        private RsaSecurityKey Key => new(rsa) { KeyId = ClientId };
        public SimulatedProvider(string issuer, string clientId, string role)
        {
            Issuer = issuer;
            ClientId = clientId;
            incomingRole = role;
        }
        public void Configure(OpenIdConnectOptions options)
        {
            var configuration = new OpenIdConnectConfiguration
            {
                Issuer = Issuer, AuthorizationEndpoint = AuthorizationEndpoint, TokenEndpoint = TokenEndpoint
            };
            configuration.SigningKeys.Add(Key);
            options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            options.Backchannel = new HttpClient(this, disposeHandler: false);
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method != HttpMethod.Post || request.RequestUri?.AbsoluteUri != TokenEndpoint)
                throw new InvalidOperationException("Unexpected provider network request in isolated OIDC test");
            var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(cancellationToken));
            var verifier = form["code_verifier"].ToString();
            PkceVerified = verifier.Length > 0 &&
                Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))) == Challenge;
            if (form["code"] != "mock-code" || !PkceVerified)
                return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = new StringContent("{\"error\":\"invalid_grant\"}", Encoding.UTF8, "application/json") };
            var now = DateTime.UtcNow;
            var jwt = new JwtSecurityToken(Issuer, ClientId,
                new[] {
                    new Claim("sub", Subject), new Claim("nonce", Nonce), new Claim("role", incomingRole),
                    new Claim("iat", new DateTimeOffset(now).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
                }, now.AddSeconds(-5), now.AddMinutes(3),
                new SigningCredentials(Key, SecurityAlgorithms.RsaSha256));
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    id_token = new JwtSecurityTokenHandler().WriteToken(jwt),
                    access_token = "mock-access", token_type = "Bearer", expires_in = 180
                }), Encoding.UTF8, "application/json")
            };
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) rsa.Dispose();
            base.Dispose(disposing);
        }
    }
}
