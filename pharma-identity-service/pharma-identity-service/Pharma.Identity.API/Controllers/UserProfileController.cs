using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.Identity.API.Extensions;
using Pharma.Identity.Application.Features.UserProfile.Queries;

namespace Pharma.Identity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserProfileController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> GetUserProfileAsync(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new GetUserProfile.GetUserProfileQuery(),
            cancellationToken
        );

        return result.ToResult();
    }
}