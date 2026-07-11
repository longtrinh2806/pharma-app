using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Domain.Ai;

namespace Pharma.AiAssistant.Application.Services;

public interface IAgentRunner
{
    IAsyncEnumerable<StreamEvent> StreamAsync(IList<LlmMessage> messages, ChatOptions options, CancellationToken cancellationToken = default);
}