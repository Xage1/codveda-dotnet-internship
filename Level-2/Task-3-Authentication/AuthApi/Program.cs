using System.Text;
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
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/me", (System.Security.Claims.ClaimsPrincipal user) =>
    Results.Ok(new { subject = user.Identity?.Name })).RequireAuthorization();
app.MapGet("/api/admin", () => Results.Ok(new { authorized = true })).RequireAuthorization("Admin");
app.MapGet("/api/reports", () => Results.Ok(new { authorized = true })).RequireAuthorization("ReportsRead");
app.Run();
