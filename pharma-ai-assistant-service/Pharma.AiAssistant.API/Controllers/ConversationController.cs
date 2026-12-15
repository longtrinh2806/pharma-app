using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.AiAssistant.Application.Features.Chat.Commands;
using Pharma.AiAssistant.Application.Features.Chat.DTOs;
using Pharma.AiAssistant.Application.Features.Chat.Interfaces;
using Pharma.AiAssistant.Application.Features.Chat.Queries;
using Pharma.SharedKernel.Presentation.Extensions;

namespace Pharma.AiAssistant.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ConversationController(IMediator mediator, IStreamMessageHandler streamMessageHandler) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    [HttpGet]
    public async Task<IResult> GetConversationsAsync(
        [FromQuery] GetConversationsRequest request,
        CancellationToken cancellationToken)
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
        CancellationToken cancellationToken)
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

    [HttpPost("{conversationId:guid}/messages/stream")]
    public async Task StreamMessageAsync(
        Guid conversationId,
        [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";

        try
        {
            await foreach (var chunk in streamMessageHandler.StreamAsync(conversationId, request.Message, cancellationToken))
            {
                await Response.WriteAsync($"data: {JsonSerializer.Serialize(chunk, JsonOptions)}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }

            await Response.WriteAsync("data: [DONE]\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // client disconnected
        }
    }
}