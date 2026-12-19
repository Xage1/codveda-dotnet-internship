using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace AuthApi.Security;

public sealed class TokenIssuer(JwtOptions options, TimeProvider clock)
{
    public string Issue(string subject, IEnumerable<string> roles, IEnumerable<string> permissions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        var now = clock.GetUtcNow().UtcDateTime;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, subject),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtRegisteredClaimNames.Iat, EpochTime.GetIntDate(now).ToString(
                System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        };
        claims.AddRange(roles.Distinct(StringComparer.Ordinal).Select(r => new Claim("role", r)));
        claims.AddRange(permissions.Distinct(StringComparer.Ordinal).Select(p => new Claim("permission", p)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));
        var token = new JwtSecurityToken(options.Issuer, options.Audience, claims,
            now, now.AddMinutes(options.AccessTokenMinutes),
            new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
