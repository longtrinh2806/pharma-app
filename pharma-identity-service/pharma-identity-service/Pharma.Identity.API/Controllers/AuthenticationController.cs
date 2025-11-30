using MediatR;
using Microsoft.AspNetCore.Mvc;
using Pharma.Identity.API.Extensions;
using Pharma.Identity.Application.Features.Authentication.Commands.Login;
using Pharma.Identity.Application.Features.Authentication.Commands.Register;
using Pharma.Identity.Application.Features.Authentication.Commands.ValidateOtp;
using Pharma.Identity.Application.Features.Authentication.DTOs;

namespace Pharma.Identity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthenticationController(IMediator mediator) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IResult> RegisterAsync([FromBody] RegisterRequest request)
    {
        var result = await mediator.Send(new RegisterCommand(request.Email, request.Password, request.ConfirmPassword));

        return result.ToResult();
    }
    
    [HttpPost("validate-otp")]
    public async Task<IResult> ValidateAsync([FromBody] ValidateOtpRequest request)
    {
        var result = await mediator.Send(new ValidateOtpCommand(request.Email, request.Otp));

        return result.ToResult();
    }

    [HttpPost("login")]
    public async Task<IResult> LoginAsync([FromBody] LoginRequest request)
    {
        var result = await mediator.Send(new LoginCommand(request.Email, request.Password));

        return result.ToResult();
    }
}