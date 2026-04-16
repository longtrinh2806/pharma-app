namespace Pharma.Identity.Application.Features.TwoFactorAuthentication.DTOs;

public class Verify2FaSetupRequest
{
    public required string Totp { get; init; }
}