using Microsoft.Extensions.Configuration;

namespace E_Commerce.Infrastructure.Identity;

/// <summary>
/// The JWT settings, read once and checked at startup, so a missing key stops the app immediately
/// instead of failing on the first login. It is a class, not a record: a record's generated
/// <c>ToString</c> would print the signing key into any log line that included it.
/// Public because the API needs the same values to validate incoming tokens.
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";
    public const int MinKeyLength = 32;

    public required string Issuer { get; init; }
    public required string Audience { get; init; }
    public required string Key { get; init; }
    public required TimeSpan Lifetime { get; init; }

    public static JwtSettings FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        var issuer = section["Issuer"];
        var audience = section["Audience"];
        var key = section["Key"];

        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
            throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must be configured.");

        if (key is null || key.Length < MinKeyLength)
            throw new InvalidOperationException(
                $"Jwt:Key must be at least {MinKeyLength} characters. Set it with user-secrets or an environment variable.");

        var minutes = int.TryParse(section["ExpiryMinutes"], out var parsed) ? parsed : 60;

        if (minutes is < 1 or > 1440)
            throw new InvalidOperationException("Jwt:ExpiryMinutes must be between 1 and 1440.");

        return new JwtSettings
        {
            Issuer = issuer,
            Audience = audience,
            Key = key,
            Lifetime = TimeSpan.FromMinutes(minutes)
        };
    }
}
