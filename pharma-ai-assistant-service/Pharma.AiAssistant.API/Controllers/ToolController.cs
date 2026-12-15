using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.AiAssistant.Application.Features.Tools.Commands;
using Pharma.AiAssistant.Application.Features.Tools.DTOs;
using Pharma.SharedKernel.Presentation.Extensions;

namespace Pharma.AiAssistant.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ToolController(IMediator mediator) : ControllerBase
{
    [HttpPost("execute")]
    public async Task<IResult> ExecuteToolAsync(
        [FromBody] ExecuteToolRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ExecuteTool.Command(request.ToolName, request.Input),
            cancellationToken
        );

        return result.ToResult(); 
    }
}