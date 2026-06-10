using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.AiAssistant.Application.Features.Chat.Commands;
using Pharma.AiAssistant.Application.Features.Chat.DTOs;
using Pharma.AiAssistant.Application.Features.Chat.Queries;
using Pharma.SharedKernel.Presentation.Extensions;

namespace Pharma.AiAssistant.API.Controllers;

[ApiController]
[Route("api/conversations")]
[Authorize]
public class ConversationController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    public async Task<IResult> CreateConversationAsync(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new CreateConversation.Command(), cancellationToken);

        return result.ToResult();
    }

    [HttpPost("{conversationId:guid}/messages")]
    public async Task<IResult> SendMessageAsync(
        Guid conversationId,
        [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new SendMessage.Command(conversationId, request.Message),
            cancellationToken);

        return result.ToResult();
    }

    [HttpGet("{conversationId:guid}")]
    public async Task<IResult> GetConversationAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetConversation.Query(conversationId), cancellationToken);

        return result.ToResult();
    }
}
