using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.Identity.API.Extensions;
using Pharma.Identity.Application.Features.TwoFactorAuthentication.Commands;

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
}