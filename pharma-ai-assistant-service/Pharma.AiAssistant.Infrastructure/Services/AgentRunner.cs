using System.Runtime.CompilerServices;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai;

namespace Pharma.AiAssistant.Infrastructure.Services;

public sealed class AgentRunner(
    ILlmAdapter llmAdapter,
    IToolExecutor toolExecutor,
    ChatOptions chatOptions) : IAgentRunner
{
    public async IAsyncEnumerable<StreamEvent> StreamAsync(
        IList<LlmMessage> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var conversation = new List<LlmMessage>(messages);
        var totalUsage = TokenUsage.Zero;
        var turns = 0;

        while (turns++ < chatOptions.MaxTurns)
        {
            var response = await llmAdapter.ChatAsync(conversation, chatOptions, cancellationToken);

            totalUsage = new TokenUsage(
                totalUsage.InputTokens + response.Usage.InputTokens,
                totalUsage.OutputTokens + response.Usage.OutputTokens
            );

            conversation.Add(new LlmMessage("assistant", response.Content));

            var toolBlocks = response.Content.OfType<ToolUseBlock>().ToList();

            if (toolBlocks.Count == 0)
            {
                var text = response.Content.OfType<TextBlock>().FirstOrDefault()?.Text ?? "";

                if (text.Length > 0)
                {
                    yield return new TextChunk(text);
                }

                yield return new DoneEvent(new RunResult(
                    text,
                    conversation.Skip(messages.Count).ToList(),
                    totalUsage,
                    turns)
                );

                yield break;
            }

            foreach (var block in toolBlocks)
            {
                yield return new ToolUseEvent(block);
            }

            var executions = await Task.WhenAll(
                toolBlocks.Select(b => toolExecutor.ExecuteAsync(b, cancellationToken)));

            var resultBlocks = new List<ContentBlock>();

            foreach (var result in executions)
            {
                var resultBlock = new ToolResultBlock(result.ToolUseId, result.Output, result.IsError);
                resultBlocks.Add(resultBlock);
                yield return new ToolResultEvent(resultBlock);
            }

            conversation.Add(new LlmMessage("user", resultBlocks));
        }

        yield return new DoneEvent(RunResult.Empty);
    }
}
