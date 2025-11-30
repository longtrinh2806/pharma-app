namespace Pharma.Identity.Application.Features.Authentication.DTOs;

public class LoginResponse
{
    public string RefreshToken { get; set; } = string.Empty;

    public string AccessToken { get; set; } = string.Empty;
}