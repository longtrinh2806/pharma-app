using Pharma.AiAssistant.Domain.Ai.Runtime;

namespace Pharma.AiAssistant.Application.Services;

public interface IAgentPool
{
    Task<RunResult> RunAsync(string agentName, string prompt, CancellationToken cancellationToken = default);
}