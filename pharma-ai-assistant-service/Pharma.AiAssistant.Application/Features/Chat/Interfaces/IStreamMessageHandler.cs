using Pharma.AiAssistant.Domain.Ai;

namespace Pharma.AiAssistant.Application.Features.Chat.Interfaces;

public interface IStreamMessageHandler
{
    IAsyncEnumerable<StreamEvent> StreamAsync(
        Guid conversationId,
        string message,
        CancellationToken cancellationToken = default
    );
}