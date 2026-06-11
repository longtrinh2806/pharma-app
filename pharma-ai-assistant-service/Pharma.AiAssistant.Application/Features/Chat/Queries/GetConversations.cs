using MediatR;
using Pharma.AiAssistant.Application.Features.Chat.DTOs;
using Pharma.SharedKernel.Application.Models;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.AiAssistant.Application.Features.Chat.Queries;

public static class GetConversations
{
    public record Query(int PageNumber, int PageSize) : IRequest<OperationResult<Pagination<ConversationsResponse>>>;

    internal sealed class Handler : IRequestHandler<Query, OperationResult<Pagination<ConversationsResponse>>>
    {
        public Task<OperationResult<Pagination<ConversationsResponse>>> Handle(Query request, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}