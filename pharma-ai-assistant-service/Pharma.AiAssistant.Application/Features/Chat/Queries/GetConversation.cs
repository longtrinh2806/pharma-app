using MediatR;
using Pharma.AiAssistant.Application.Features.Chat.DTOs;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.AiAssistant.Application.Features.Chat.Queries;

public static class GetConversation
{
    public record Query(Guid ConversationId) : IRequest<OperationResult<ConversationResponse>>;

    internal sealed class Handler : IRequestHandler<Query, OperationResult<ConversationResponse>>
    {
        public Task<OperationResult<ConversationResponse>> Handle(Query request, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
