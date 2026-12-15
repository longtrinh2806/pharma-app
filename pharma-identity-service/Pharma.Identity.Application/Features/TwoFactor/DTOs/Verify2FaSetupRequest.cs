namespace Pharma.Identity.Application.Features.TwoFactor.DTOs;

public class Verify2FaSetupRequest
{
    public required string Totp { get; init; }
}