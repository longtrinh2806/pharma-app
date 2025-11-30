namespace Pharma.Identity.Application.Common.Abstractions;

public interface IJwtTokenService
{
    string GenerateAccessToken(Ulid userId, string email);
    string GenerateRefreshToken();
}