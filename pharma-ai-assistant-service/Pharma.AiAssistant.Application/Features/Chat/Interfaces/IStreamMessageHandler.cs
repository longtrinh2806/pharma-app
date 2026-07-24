using Pharma.AiAssistant.Domain.Ai;
using Pharma.AiAssistant.Domain.Ai.Runtime;

namespace Pharma.AiAssistant.Application.Features.Chat.Interfaces;

public interface IStreamMessageHandler
{
    IAsyncEnumerable<StreamEvent> StreamAsync(
        Guid conversationId,
        string message,
        CancellationToken cancellationToken = default
    );
}