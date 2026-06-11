using MediatR;
using Pharma.AiAssistant.Application.Features.Chat.DTOs;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.AiAssistant.Application.Features.Chat.Queries;

public static class GetConversationDetail
{
    public record Query(Guid ConversationId, int PageNumber, int PageSize) : IRequest<OperationResult<ConversationDetailResponse>>;

    internal sealed class Handler : IRequestHandler<Query, OperationResult<ConversationDetailResponse>>
    {
        public Task<OperationResult<ConversationDetailResponse>> Handle(Query request, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
