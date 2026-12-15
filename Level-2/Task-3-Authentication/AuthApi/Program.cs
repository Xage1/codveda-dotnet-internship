using System.Text;
using AuthApi.Persistence;
using Npgsql;
using Microsoft.AspNetCore.Identity;
using System.Threading.RateLimiting;
using AuthApi.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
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
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
