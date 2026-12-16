using E_Commerce.Domain.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

namespace E_Commerce.Infrastructure.Identity;

/// <summary>
/// Writes a signed JWT for a user. A singleton: the signing credentials are built once and reused,
/// and nothing here holds per-request state.
/// </summary>
internal sealed class JwtTokenGenerator(JwtSettings settings, TimeProvider timeProvider)
    : ITokenGenerator
{
    private static readonly JsonWebTokenHandler _handler = new();

    private readonly SigningCredentials _credentials = new(new SymmetricSecurityKey(
        Encoding.UTF8.GetBytes(settings.Key)), SecurityAlgorithms.HmacSha256);

    public AccessToken Create(UserAccount user)
    {
        var now = timeProvider.GetUtcNow();
        var expires = now.Add(settings.Lifetime);

        var claims = new List<Claim>
        {
            new(AuthClaims.UserId, user.Id.ToString()),
            new(AuthClaims.Email, user.Email),
            new(AuthClaims.Name, user.DisplayName),
            new("jti", Guid.NewGuid().ToString())   // a unique id per token, for logs and a future revocation list
        };

        claims.AddRange(user.Roles.Select(role => new Claim(AuthClaims.Role, role)));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = _credentials
        };

        return new AccessToken(_handler.CreateToken(descriptor), expires);
    }
}
