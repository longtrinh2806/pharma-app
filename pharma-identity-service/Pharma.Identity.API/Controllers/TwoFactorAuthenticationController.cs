using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.Identity.Application.Features.TwoFactorAuthentication.Commands;
using Pharma.Identity.Application.Features.TwoFactorAuthentication.DTOs;
using Pharma.SharedKernel.Presentation.Extensions;

namespace Pharma.Identity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TwoFactorAuthenticationController(IMediator mediator) : ControllerBase
{
    [HttpPost("setup/initialize")]
    public async Task<IResult> Initialize2FaSetupAsync(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new Initialize2FaSetup.Initialize2FaSetupCommand(), cancellationToken);
        return result.ToResult();
    }
    
    [HttpPost("setup/verify")]
    public async Task<IResult> Verify2FaSetupAsync([FromBody] Verify2FaSetupRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new Verify2FaSetup.Verify2FaSetupCommand(request.Totp), cancellationToken);
        return result.ToResult();
    }
}