namespace Pharma.Identity.Application.Features.Authentication.DTOs;

public class VerifyTwoFactorLoginRequest
{
    public required string TwoFactorToken { get; set; }

    public required string Code { get; set; }
}
