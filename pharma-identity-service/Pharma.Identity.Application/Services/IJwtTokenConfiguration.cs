namespace Pharma.Identity.Application.Services;

public interface IJwtTokenConfiguration
{
    string Issuer { get; }
    string Audience { get; }
    string SecretKey { get; }
    int AccessTokenExpirationMinutes { get; }
    int RefreshTokenExpirationDays { get; }
    string RefreshTokenCookiePath { get; }
}