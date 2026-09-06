namespace Pharma.Identity.Application.Features.Authentication.DTOs;

public record GoogleLoginResponse(
    bool RequiresPasswordSetup,
    string? SetupToken,
    bool RequiresTwoFactor,
    string? AccessToken,
    string? RefreshToken,
    string? TwoFactorToken
);