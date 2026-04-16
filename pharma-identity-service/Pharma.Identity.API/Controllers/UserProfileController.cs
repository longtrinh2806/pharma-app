using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.Identity.Application.Features.UserProfile.Commands;
using Pharma.Identity.Application.Features.UserProfile.DTOs;
using Pharma.Identity.Application.Features.UserProfile.Queries;
using Pharma.SharedKernel.Presentation.Extensions;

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
            new GetUserProfile.Query(),
            cancellationToken
        );

        return result.ToResult();
    }

    [HttpPut]
    public async Task<IResult> UpdateUserProfileAsync([FromBody] UpdateUserProfileRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateUserProfile.Command(request.FirstName, request.LastName);

        var result = await mediator.Send(command, cancellationToken);

        return result.ToResult();
    }
}