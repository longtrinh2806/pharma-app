using System.Collections.Concurrent;
using Pharma.AiAssistant.Application.MultiAgent;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai.Messages;
using Pharma.AiAssistant.Domain.Ai.Runtime;

namespace Pharma.AiAssistant.Infrastructure.MultiAgent;

public sealed class AgentPool(
    IAgentRunner agentRunner,
    AgentDefinitionRegistry agentDefinitions,
    ChatOptions baseChatOptions,
    int maxConcurrency = 2
) : IAgentPool
{
    private readonly SemaphoreSlim _poolSemaphore = new(maxConcurrency, maxConcurrency);
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _agentLocks = new();

    public async Task<RunResult> RunAsync(string agentName, string prompt, CancellationToken cancellationToken = default)
    {
        var definition = agentDefinitions.Get(agentName);
        var agentLock = _agentLocks.GetOrAdd(agentName, static _ => new SemaphoreSlim(1, 1));

        await agentLock.WaitAsync(cancellationToken);
        try
        {
            await _poolSemaphore.WaitAsync(cancellationToken);
            try
            {
                var options = baseChatOptions with { SystemPrompt = definition.SystemPrompt };
                var messages = new List<LlmMessage> { LlmMessage.UserText(prompt) };

                return await DrainAsync(agentRunner.StreamAsync(messages, options, cancellationToken), cancellationToken);
            }
            finally
            {
                _poolSemaphore.Release();
            }
        }
        finally
        {
            agentLock.Release();
        }
    }

    private static async Task<RunResult> DrainAsync(
        IAsyncEnumerable<StreamEvent> stream,
        CancellationToken cancellationToken)
    {
        await foreach (var streamEvent in stream.WithCancellation(cancellationToken))
        {
            if (streamEvent is DoneEvent done)
            {
                return done.Result;
            }
        }

        throw new InvalidOperationException("AgentPool: agent stream ended without a DoneEvent.");
    }
}
