using MediatR;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.AiAssistant.Application.Features.Chat.Commands;

public static class SendMessage
{
    public record Command(
        Guid ConversationId,
        string Message
    ) : IRequest<OperationResult<string>>;

    internal sealed class Handler : IRequestHandler<Command, OperationResult<string>>
    {
        public Task<OperationResult<string>> Handle(Command request, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
