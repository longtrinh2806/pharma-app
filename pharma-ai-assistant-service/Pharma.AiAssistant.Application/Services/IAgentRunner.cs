using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Domain.Ai;
using Pharma.AiAssistant.Domain.Ai.Messages;
using Pharma.AiAssistant.Domain.Ai.Runtime;

namespace Pharma.AiAssistant.Application.Services;

public interface IAgentRunner
{
    IAsyncEnumerable<StreamEvent> StreamAsync(IList<LlmMessage> messages, ChatOptions options, CancellationToken cancellationToken = default);
}