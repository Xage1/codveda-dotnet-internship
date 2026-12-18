using System.Text;
using AuthApi.Persistence;
using Npgsql;
using Microsoft.AspNetCore.Identity;
using System.Threading.RateLimiting;
using AuthApi.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new();
if (!jwt.IsValid())
    throw new InvalidOperationException("Configure Jwt issuer, audience and a strong signing key of at least 32 UTF-8 bytes.");
builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TokenIssuer>();
builder.Services.AddSingleton<PasswordCredentials>();
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(
    builder.Configuration.GetConnectionString("Auth")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Auth.")));
builder.Services.AddScoped<UserStore>();
builder.Services.AddScoped<RefreshStore>();
builder.Services.AddScoped<ExternalIdentityStore>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("credentials", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
        }));
});
var authentication = builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = jwt.Issuer,
            ValidateAudience = true, ValidAudience = jwt.Audience,
            ValidateLifetime = true, RequireExpirationTime = true,
            ValidateIssuerSigningKey = true, RequireSignedTokens = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            ClockSkew = TimeSpan.Zero, NameClaimType = "sub", RoleClaimType = "role"
        };
    });
authentication.AddCookie("External", options =>
{
    options.Cookie.Name = "__Host-auth-external";
    options.Cookie.Path = "/";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
    options.SlidingExpiration = false;
});
var enabledProviders = new HashSet<string>(StringComparer.Ordinal);
foreach (var provider in new[] { "Google", "Microsoft" })
{
    var settings = builder.Configuration.GetSection($"ExternalProviders:{provider}").Get<ExternalProviderOptions>() ?? new();
    if (!settings.Enabled) continue;
    var authority = settings.GetAuthority(provider);
    enabledProviders.Add(provider);
    authentication.AddOpenIdConnect(provider, options =>
    {
        options.SignInScheme = "External";
        options.Authority = authority;
        options.ClientId = settings.ClientId;
        options.ClientSecret = settings.ClientSecret;
        options.CallbackPath = $"/signin-{provider.ToLowerInvariant()}";
        options.ResponseType = "code";
        options.UsePkce = true;
        options.RequireHttpsMetadata = true;
        options.MapInboundClaims = false;
        options.SaveTokens = false;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Events.OnTokenValidated = async context =>
        {
            var subject = context.Principal?.FindFirst("sub")?.Value;
            var issuer = context.SecurityToken.Issuer;
            if (string.IsNullOrEmpty(subject))
            {
                context.Fail("Missing external subject.");
                return;
            }
            var store = context.HttpContext.RequestServices.GetRequiredService<ExternalIdentityStore>();
            var user = await store.FindAsync(issuer, subject, context.HttpContext.RequestAborted);
            if (user is null)
            {
                context.Fail("External identity is not provisioned.");
                return;
            }
            context.Principal = new System.Security.Claims.ClaimsPrincipal(
                new System.Security.Claims.ClaimsIdentity(new[]
                {
                    new System.Security.Claims.Claim("external_issuer", issuer),
                    new System.Security.Claims.Claim("external_subject", subject)
                }, "External"));
        };
        options.Events.OnRemoteFailure = context =>
        {
            context.HandleResponse();
            context.Response.StatusCode = 401;
            return Task.CompletedTask;
        };
    });
}
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
    options.AddPolicy("ReportsRead", policy => policy.RequireClaim("permission", "reports.read"));
});
var app = builder.Build();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/me", (System.Security.Claims.ClaimsPrincipal user) =>
    Results.Ok(new { subject = user.Identity?.Name })).RequireAuthorization();
app.MapGet("/api/admin", () => Results.Ok(new { authorized = true })).RequireAuthorization("Admin");
app.MapGet("/api/reports", () => Results.Ok(new { authorized = true })).RequireAuthorization("ReportsRead");
app.MapPost("/api/auth/register", async (Credentials input, UserStore users,
    PasswordCredentials passwords, CancellationToken ct) =>
{
    var email = NormalizeEmail(input.Email);
    if (email is null || input.Password is null || input.Password.Length is < 12 or > 256
        || string.IsNullOrWhiteSpace(input.Password))
        return Results.BadRequest(new { error = "Invalid email or password." });
    var user = new AuthUser { NormalizedEmail = email };
    user.PasswordHash = passwords.Hash(user.Subject, input.Password);
    // Registration never accepts client-supplied roles.
    await users.RegisterAsync(user, ct);
    // Same response for duplicate accounts to avoid disclosing registration status.
    return Results.Accepted();
}).RequireRateLimiting("credentials");
app.MapPost("/api/auth/login", async (Credentials input, UserStore users,
    PasswordCredentials passwords, TokenIssuer issuer, RefreshStore refresh, HttpContext context, CancellationToken ct) =>
{
    var email = NormalizeEmail(input.Email);
    if (email is null || string.IsNullOrEmpty(input.Password) || input.Password.Length > 256)
        return Results.Unauthorized();
    var user = await users.FindAsync(email, ct);
    var result = passwords.Verify(user?.Subject ?? "", user?.PasswordHash, input.Password);
    if (user is null || !user.IsEnabled || result == PasswordVerificationResult.Failed)
        return Results.Unauthorized();
    if (result == PasswordVerificationResult.SuccessRehashNeeded &&
        !await users.RehashAsync(user.Id, user.PasswordHash!,
            passwords.Hash(user.Subject, input.Password), ct))
        return Results.Unauthorized();
    var refreshToken = await refresh.CreateAsync(user.Id, ct);
    if (refreshToken is null) return Results.Unauthorized();
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(new { accessToken = issuer.Issue(user.Subject, user.Roles, user.Permissions),
        refreshToken, tokenType = "Bearer" });
}).RequireRateLimiting("credentials");
app.MapPost("/api/auth/refresh", async (RefreshRequest input, RefreshStore refresh,
    TokenIssuer issuer, HttpContext context, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    var grant = await refresh.RotateAsync(input.RefreshToken, ct);
    if (grant is null) return Results.Unauthorized();
    return Results.Ok(new {
        accessToken = issuer.Issue(grant.User.Subject, grant.User.Roles, grant.User.Permissions),
        refreshToken = grant.Token, tokenType = "Bearer"
    });
}).RequireRateLimiting("credentials");
app.MapGet("/api/auth/external/{provider}", (string provider, HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    if (!enabledProviders.Contains(provider)) return Results.NotFound();
    return Results.Challenge(new AuthenticationProperties
    {
        RedirectUri = "/api/auth/external/complete"
    }, new[] { provider });
}).RequireRateLimiting("credentials");
app.MapGet("/api/auth/external/complete", async (HttpContext context,
    ExternalIdentityStore store, RefreshStore refresh, TokenIssuer issuer, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    var result = await context.AuthenticateAsync("External");
    await context.SignOutAsync("External");
    var externalIssuer = result.Principal?.FindFirst("external_issuer")?.Value;
    var subject = result.Principal?.FindFirst("external_subject")?.Value;
    if (!result.Succeeded || externalIssuer is null || subject is null)
        return Results.Unauthorized();
    var user = await store.FindAsync(externalIssuer, subject, ct);
    if (user is null) return Results.Unauthorized();
    var token = await refresh.CreateAsync(user.Id, ct);
    if (token is null) return Results.Unauthorized();
    return Results.Ok(new { accessToken = issuer.Issue(user.Subject, user.Roles, user.Permissions),
        refreshToken = token, tokenType = "Bearer" });
}).RequireRateLimiting("credentials");
app.Run();

static string? NormalizeEmail(string? value)
{
    if (string.IsNullOrWhiteSpace(value) || value.Length > 320) return null;
    var trimmed = value.Trim();
    if (!System.Net.Mail.MailAddress.TryCreate(trimmed, out var address) ||
        !string.Equals(address.Address, trimmed, StringComparison.Ordinal)) return null;
    return trimmed.ToUpperInvariant();
}

public sealed record Credentials(string? Email, string? Password);
public sealed record RefreshRequest(string? RefreshToken);
public partial class Program { }
