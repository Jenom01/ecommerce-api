using E_Commerce.Domain.Identity;
using E_Commerce.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace E_Commerce.API.Authentication;

/// <summary>
/// Tells the API how to validate the tokens that <c>JwtTokenGenerator</c> issues. It reads the same
/// settings, so the signing key, issuer and audience cannot differ between the two sides.
/// </summary>
internal static class JwtAuthenticationExtensions
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwt = JwtSettings.FromConfiguration(configuration);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = jwt.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),   // the default is 5 minutes
                NameClaimType = AuthClaims.Name,
                RoleClaimType = AuthClaims.Role
            };
        });

        services.AddAuthorization(options =>
            options.AddPolicy(AuthorizationPolicies.AdminOnly,
                policy => policy.RequireRole(Roles.Admin, Roles.SuperAdmin)));

        return services;
    }
}
