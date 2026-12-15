using MediatR;
using Pharma.AiAssistant.Application.Features.Chat.DTOs;
using Pharma.AiAssistant.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.Models;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.AiAssistant.Application.Features.Chat.Queries;

public static class GetConversations
{
    public record Query(int PageNumber, int PageSize) : IRequest<OperationResult<Pagination<ConversationsResponse>>>;

    internal sealed class Handler(
        ICurrentUser currentUser,
        IReadOnlyRepository<Conversation> conversationRepository
    ) : IRequestHandler<Query, OperationResult<Pagination<ConversationsResponse>>>
    {
        public async Task<OperationResult<Pagination<ConversationsResponse>>> Handle(Query request, CancellationToken ctx)
        {
            var conversations = await conversationRepository.FindAsync(
                predicate: conversation => conversation.UserId == currentUser.UserId,
                include: null,
                orderBy: conservation => conservation.OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt),
                selector: conversation => new ConversationsResponse
                {
                    ConversationId = conversation.ConversationId,
                    UpdatedAt = conversation.UpdatedAt ?? conversation.CreatedAt,
                    Title = conversation.Title
                },
                pageNumber: request.PageNumber,
                pageSize: request.PageSize,
                cancellationToken: ctx
            );

            return OperationResult.Ok(conversations);
        }
    }
}