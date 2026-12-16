using MediatR;
using Pharma.AiAssistant.Application.Features.Chat.DTOs;
using Pharma.AiAssistant.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.AiAssistant.Application.Features.Chat.Queries;

public static class GetConversationDetail
{
    public record Query(Guid ConversationId, int PageNumber, int PageSize) : IRequest<OperationResult<ConversationDetailResponse>>;

    internal sealed class Handler(
        IReadOnlyRepository<Message> messageRepository
    ) : IRequestHandler<Query, OperationResult<ConversationDetailResponse>>
    {
        public async Task<OperationResult<ConversationDetailResponse>> Handle(
            Query request,
            CancellationToken cancellationToken)
        {
            var messages = await messageRepository.FindAsync(
                predicate: m => m.ConversationId == request.ConversationId,
                include: null,
                orderBy: q => q.OrderByDescending(m => m.CreatedAt),
                selector: m => new ChatMessageResponse(
                    m.MessageId,
                    m.Role,
                    m.Content,
                    m.CreatedAt,
                    m.ToolCalls),
                pageNumber: request.PageNumber,
                pageSize: request.PageSize,
                cancellationToken
            );

            return OperationResult.Ok(new ConversationDetailResponse(request.ConversationId, messages));
        }
    }
}