using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Domain.Ai;
using Pharma.AiAssistant.Domain.Ai.Messages;
using Pharma.AiAssistant.Domain.Ai.Runtime;

namespace Pharma.AiAssistant.Application.Services;

public interface ILlmAdapter
{
    Task<LlmResponse> ChatAsync(
        IList<LlmMessage> messages,
        ChatOptions options,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<StreamEvent> StreamAsync(
        IList<LlmMessage> messages,
        ChatOptions options,
        CancellationToken cancellationToken = default);
}
