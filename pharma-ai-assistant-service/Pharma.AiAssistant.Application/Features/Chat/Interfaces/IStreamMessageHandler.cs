namespace Pharma.AiAssistant.Application.Features.Chat.Interfaces;

public interface IStreamMessageHandler
{
    IAsyncEnumerable<string> StreamAsync(
        Guid conversationId,
        string message,
        CancellationToken cancellationToken = default
    );
}