using MediatR;
using Microsoft.AspNetCore.Mvc;
using Pharma.Identity.Application.Features.Authentication.Commands;
using Pharma.Identity.Application.Features.Authentication.DTOs;
using Pharma.Identity.Application.Services;
using Pharma.SharedKernel.Application.OperationResult;
using Pharma.SharedKernel.Presentation.Extensions;

namespace Pharma.Identity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthenticationController(IMediator mediator, IJwtTokenConfiguration jwtTokenConfiguration) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IResult> RegisterAsync([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new Register.Command(request.Email, request.Password, request.ConfirmPassword),
            cancellationToken
        );

        return result.ToResult();
    }

    [HttpPost("resend-email-otp")]
    public async Task<IResult> ResendEmailOtpAsync([FromBody] ResendEmailOtpRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ResendEmailOtp.Command(request.Email), cancellationToken);

        return result.ToResult();
    }

    [HttpPost("validate-email-otp")]
    public async Task<IResult> ValidateEmailOtpAsync([FromBody] ValidateOtpRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ValidateEmailOtp.Command(request.Email, request.Otp),
            cancellationToken
        );

        return result.ToResult();
    }

    [HttpPost("login")]
    public async Task<IResult> LoginAsync([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new Login.Command(request.Email, request.Password), cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ToResult();
        }

        if (result.Value?.RefreshToken is not null)
        {
            SetRefreshTokenCookie(result.Value.RefreshToken);
        }

        return OperationResult.Ok(new HttpLoginResponse(
            RequiresTwoFactor: result.Value!.RequiresTwoFactor,
            AccessToken: result.Value.AccessToken,
            TwoFactorToken: result.Value.TwoFactorToken
        )).ToResult();
    }

    [HttpPost("login/two-factor")]
    public async Task<IResult> VerifyTwoFactorLogin([FromBody] VerifyTwoFactorLoginRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new VerifyTwoFactorLogin.Command(request.TwoFactorToken, request.Code),
            cancellationToken
        );

        if (!result.IsSuccess)
        {
            return result.ToResult();
        }

        if (result.Value?.RefreshToken is not null)
        {
            SetRefreshTokenCookie(result.Value.RefreshToken);
        }

        return OperationResult.Ok(new HttpLoginResponse(
            RequiresTwoFactor: false,
            AccessToken: result.Value!.AccessToken,
            TwoFactorToken: null)
        ).ToResult();
    }

    [HttpPost("refresh-token")]
    public async Task<IResult> RefreshTokenAsync(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies["refreshToken"];

        if (string.IsNullOrEmpty(refreshToken))
        {
            return OperationResult.Unauthorized().ToResult();
        }

        var result = await mediator.Send(
            new RefreshToken.Command(refreshToken),
            cancellationToken
        );

        if (!result.IsSuccess)
        {
            return result.ToResult();
        }

        if (result.Value?.RefreshToken is not null)
        {
            SetRefreshTokenCookie(result.Value.RefreshToken);
        }

        return OperationResult.Ok(new HttpLoginResponse(
            RequiresTwoFactor: result.Value!.RequiresTwoFactor,
            AccessToken: result.Value.AccessToken,
            TwoFactorToken: result.Value.TwoFactorToken)
        ).ToResult();
    }

    [HttpPost("logout")]
    public async Task<IResult> LogoutAsync(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies["refreshToken"];

        if (!string.IsNullOrEmpty(refreshToken))
        {
            await mediator.Send(new Logout.Command(refreshToken), cancellationToken);
        }

        Response.Cookies.Delete("refreshToken", new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/authentication/refresh-token"
        });

        return OperationResult.Ok(true).ToResult();
    }

    #region Private Methods

    private void SetRefreshTokenCookie(string refreshToken)
    {
        var expirationDays = jwtTokenConfiguration.RefreshTokenExpirationDays;

        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTime.UtcNow.AddDays(expirationDays),

            // 2. Best Practice: Restrict the cookie to ONLY the refresh-token endpoint
            Path = "/api/authentication/refresh-token"
        };

        Response.Cookies.Append("refreshToken", refreshToken, cookieOptions);
    }

    private record HttpLoginResponse(bool RequiresTwoFactor, string? AccessToken, string? TwoFactorToken);

    #endregion
}