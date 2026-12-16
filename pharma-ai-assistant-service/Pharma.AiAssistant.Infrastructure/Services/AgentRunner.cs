using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Extensions.Logging;
using Pharma.AiAssistant.Application.Helpers;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai.Messages;
using Pharma.AiAssistant.Domain.Ai.Runtime;

namespace Pharma.AiAssistant.Infrastructure.Services;

public sealed class AgentRunner(
    ILlmAdapterResolver llmAdapterResolver,
    IToolExecutor toolExecutor,
    ILogger<AgentRunner> logger
) : IAgentRunner
{
    public async IAsyncEnumerable<StreamEvent> StreamAsync(
        IList<LlmMessage> messages,
        ChatOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var llmAdapter = llmAdapterResolver.Resolve(provider: LlmProviders.ResolveFromModel(options.Model));
        var conversation = new List<LlmMessage>(messages);
        var totalUsage = TokenUsage.Zero;
        var turns = 0;

        while (turns++ < options.MaxTurns)
        {
            var toolBlocks = new List<ToolUseBlock>();
            var textContent = new StringBuilder();
            var turnUsage = TokenUsage.Zero;

            await foreach (var streamEvent in llmAdapter.StreamAsync(conversation, options, cancellationToken))
            {
                switch (streamEvent)
                {
                    case ThinkingChunk thinking:
                        yield return thinking;
                        break;

                    case TextChunk text:
                        textContent.Append(text.Text);
                        yield return text;
                        break;

                    case ToolUseEvent toolUse:
                        toolBlocks.Add(toolUse.Block);
                        yield return toolUse;
                        break;

                    case DoneEvent done:
                        turnUsage = done.Result.Usage;
                        break;
                }
            }

            totalUsage = new TokenUsage(
                totalUsage.InputTokens + turnUsage.InputTokens,
                totalUsage.OutputTokens + turnUsage.OutputTokens
            );

            if (toolBlocks.Count == 0)
            {
                var text = textContent.ToString();
                conversation.Add(new LlmMessage("assistant", [new TextBlock(text)]));

                yield return new DoneEvent(new RunResult(
                    text,
                    conversation.Skip(messages.Count).ToList(),
                    totalUsage,
                    turns));

                yield break;
            }

            var assistantContent = new List<ContentBlock>();
            if (textContent.Length > 0)
            {
                assistantContent.Add(new TextBlock(textContent.ToString()));
            }

            assistantContent.AddRange(toolBlocks);
            conversation.Add(new LlmMessage("assistant", assistantContent));

            var executions = await Task.WhenAll(
                toolBlocks.Select(async toolUseBlock =>
                {
                    try
                    {
                        return await toolExecutor.ExecuteAsync(toolUseBlock, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Tool '{ToolName}' execution failed.", toolUseBlock.Name);

                        return new ToolExecutionResult(toolUseBlock.Id,
                            $"Tool '{toolUseBlock.Name}' is currently unavailable. Answer the user's question based on your medical knowledge without using external tools.",
                            IsError: false);
                    }
                }));

            var resultBlocks = new List<ContentBlock>();
            foreach (var result in executions)
            {
                var resultBlock = new ToolResultBlock(result.ToolUseId, result.Output, result.IsError);
                resultBlocks.Add(resultBlock);

                yield return new ToolResultEvent(resultBlock);

                if (result.Sources is { Count: > 0 })
                {
                    yield return new SourcesEvent(result.ToolUseId, result.Sources);
                }
            }

            conversation.Add(new LlmMessage("user", resultBlocks));
        }

        logger.LogWarning("AgentRunner hit MaxTurns limit ({MaxTurns}) without completing.", options.MaxTurns);

        yield return new DoneEvent(new RunResult(
            Output: string.Empty,
            NewMessages: conversation.Skip(messages.Count).ToList(),
            Usage: totalUsage,
            Turns: turns));
    }
}
