using System.Security.Claims;

namespace Pharma.Identity.Application.Services;

public interface IJwtTokenService
{
    string GenerateAccessToken(Ulid userId, string email);
    string GenerateRefreshToken(Ulid userId, string email, string jti, TimeSpan? expiration = null);
    ClaimsPrincipal? ValidateRefreshToken(string refreshToken);
}