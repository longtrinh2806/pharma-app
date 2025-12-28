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
    [HttpPost("initialize")]
    public async Task<IResult> InitializeSetupAsync(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new InitializeSetup.InitializeSetupCommand(), cancellationToken);
        return result.ToResult();
    }
}