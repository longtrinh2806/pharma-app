using MediatR;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.AiAssistant.Application.Features.Chat.Commands;

public static class CreateConversation
{
    public record Command : IRequest<OperationResult<Guid>>;

    internal sealed class Handler : IRequestHandler<Command, OperationResult<Guid>>
    {
        public Task<OperationResult<Guid>> Handle(Command request, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
