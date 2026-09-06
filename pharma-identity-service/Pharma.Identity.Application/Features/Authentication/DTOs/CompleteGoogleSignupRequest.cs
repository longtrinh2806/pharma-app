namespace Pharma.Identity.Application.Features.Authentication.DTOs;

public class CompleteGoogleSignupRequest
{
    public required string SetupToken { get; set; }

    public required string Password { get; set; }

    public required string ConfirmPassword { get; set; }
}