using MediatR;
using Pharma.AiAssistant.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.AiAssistant.Application.Features.Chat.Commands;

public static class CreateConversation
{
    public record Command : IRequest<OperationResult<Guid>>;

    internal sealed class Handler(
        ICurrentUser currentUser,
        IGenericRepository<Conversation> conversationRepository
    ) : IRequestHandler<Command, OperationResult<Guid>>
    {
        public async Task<OperationResult<Guid>> Handle(Command request, CancellationToken cancellationToken)
        {
            var conversation = new Conversation
            {
                ConversationId = Guid.CreateVersion7(),
                UserId = currentUser.UserId
            };

            await conversationRepository.AddAsync(conversation, cancellationToken);

            return OperationResult.Ok(conversation.ConversationId);
        }
    }
}
