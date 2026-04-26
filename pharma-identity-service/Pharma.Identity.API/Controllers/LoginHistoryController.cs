using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.Identity.Application.Features.LoginHistories.DTOs;
using Pharma.Identity.Application.Features.LoginHistories.Queries;
using Pharma.SharedKernel.Presentation.Extensions;

namespace Pharma.Identity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LoginHistoryController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> GetUserLoginHistories(
        [FromQuery] LoginHistoryRequest request,
        CancellationToken cancellationToken
    )
    {
        var result = await mediator.Send(
            new GetUserLoginHistories.Query(request.PageNumber, request.PageSize),
            cancellationToken
        );

        return result.ToResult();
    }
}