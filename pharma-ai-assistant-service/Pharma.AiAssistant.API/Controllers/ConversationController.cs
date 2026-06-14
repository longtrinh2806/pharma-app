using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.AiAssistant.Application.Features.Chat.Commands;
using Pharma.AiAssistant.Application.Features.Chat.DTOs;
using Pharma.AiAssistant.Application.Features.Chat.Queries;
using Pharma.SharedKernel.Presentation.Extensions;

namespace Pharma.AiAssistant.API.Controllers;

[ApiController]
[Route("api/conversation")]
[Authorize]
public class ConversationController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> GetConversationsAsync(
        [FromQuery] GetConversationsRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new GetConversations.Query(request.PageNumber, request.PageSize),
            cancellationToken
        );

        return result.ToResult();
    }

    [HttpGet("{conversationId:guid}")]
    public async Task<IResult> GetConversationDetailAsync(
        Guid conversationId,
        [FromQuery] GetConversationDetailRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new GetConversationDetail.Query(conversationId, request.PageNumber, request.PageSize),
            cancellationToken
        );

        return result.ToResult();
    }
    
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
}
