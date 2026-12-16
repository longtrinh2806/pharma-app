using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Pharma.AiAssistant.Application.Features.Chat.Interfaces;
using Pharma.AiAssistant.Application.Helpers;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai.Messages;
using Pharma.AiAssistant.Domain.Ai.Runtime;
using Pharma.AiAssistant.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;

namespace Pharma.AiAssistant.Application.Features.Chat.Commands;

public sealed class StreamMessageHandler(
    ILlmAdapterResolver llmAdapterResolver,
    IAgentRunner agentRunner,
    ChatOptions chatOptions,
    IGenericRepository<Message> messageRepository,
    IGenericRepository<Conversation> conversationRepository,
    ILogger<StreamMessageHandler> logger
) : IStreamMessageHandler
{
    private const int WindowSize = 20;
    private const int SummarizeThreshold = 20;

    public async IAsyncEnumerable<StreamEvent> StreamAsync(
        Guid conversationId,
        string message,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("No message provided.");
        }

        var conversation = await conversationRepository.GetFirstOrDefaultAsync(
            c => c.ConversationId == conversationId, cancellationToken
        ) ?? throw new InvalidOperationException("Conversation does not exist.");

        await messageRepository.AddAsync(new Message
        {
            MessageId = Guid.CreateVersion7(),
            ConversationId = conversationId,
            Content = message,
            Role = "user"
        }, cancellationToken);

        await TrySummarizeAsync(conversation, conversationId, cancellationToken);

        var recentMessages = await messageRepository.FindAsync(
            predicate: m => m.ConversationId == conversationId,
            orderBy: q => q.OrderByDescending(m => m.CreatedAt),
            skip: null,
            take: WindowSize,
            cancellationToken: cancellationToken);

        var llmMessages = new List<LlmMessage>();

        if (!string.IsNullOrEmpty(conversation.Summary))
        {
            llmMessages.Add(LlmMessage.UserText($"[Previous context summary]\n{conversation.Summary}"));
        }

        llmMessages.AddRange(recentMessages
            .AsEnumerable()
            .Reverse()
            .Select(m => m.Role == "user"
                ? LlmMessage.UserText(m.Content)
                : LlmMessage.AssistantText(m.Content))
        );

        var fullText = new StringBuilder();
        var toolCalls = new List<ToolCall>();

        await foreach (var streamEvent in agentRunner.StreamAsync(llmMessages, chatOptions, cancellationToken))
        {
            switch (streamEvent)
            {
                case TextChunk textChunk:
                    fullText.Append(textChunk.Text);
                    break;
                case ToolUseEvent { Block: var block }:
                    var query = block.Input["query"] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
                    toolCalls.Add(new ToolCall(block.Id, block.Name, query, []));
                    break;
                case SourcesEvent sources:
                    var index = toolCalls.FindIndex(c => c.ToolUseId == sources.ToolUseId);
                    if (index >= 0) toolCalls[index] = toolCalls[index] with { Sources = sources.Sources };
                    break;
                case DoneEvent:
                {
                    await messageRepository.AddAsync(new Message
                    {
                        MessageId = Guid.CreateVersion7(),
                        ConversationId = conversationId,
                        Content = fullText.ToString(),
                        ToolCalls = toolCalls.Count > 0 ? toolCalls : null,
                        Role = "assistant",
                        Model = chatOptions.Model
                    }, CancellationToken.None);
                    break;
                }
            }

            yield return streamEvent;
        }

        if (conversation.Title is not null)
        {
            yield break;
        }

        var totalCount = await messageRepository.CountAsync(
            m => m.ConversationId == conversationId,
            CancellationToken.None);

        if (totalCount == 2)
        {
            try
            {
                await GenerateTitleAsync(conversation, message, CancellationToken.None);
            }
            catch (Exception ex)
            {
                // The answer is already saved and streamed; a title failure must not abort the response.
                logger.LogError(ex, "Failed to generate title for conversation {ConversationId}", conversationId);
            }
        }
    }

    #region Private Methods

    private async Task TrySummarizeAsync(Conversation conversation, Guid conversationId, CancellationToken cancellationToken)
    {
        var messageCount = await messageRepository.CountAsync(m => m.ConversationId == conversationId, cancellationToken);

        if (messageCount < conversation.SummarizedUpToCount + WindowSize + SummarizeThreshold) return;

        var newMessageCount = messageCount - conversation.SummarizedUpToCount - WindowSize;

        var newMessages = await messageRepository.FindAsync(
            predicate: m => m.ConversationId == conversationId,
            orderBy: q => q.OrderBy(m => m.CreatedAt),
            skip: conversation.SummarizedUpToCount,
            take: newMessageCount,
            cancellationToken: cancellationToken);

        conversation.Summary = await GenerateSummaryAsync(newMessages, conversation.Summary, cancellationToken);
        conversation.SummarizedUpToCount = messageCount - WindowSize;

        await conversationRepository.UpdateAsync(conversation, cancellationToken);
    }

    private async Task<string> GenerateSummaryAsync(List<Message> messages, string? existingSummary, CancellationToken cancellationToken)
    {
        var transcript = string.Join("\n", messages.Select(m => $"{m.Role}: {m.Content}"));

        var prompt = existingSummary is null
            ? $"Summarize the following conversation concisely, preserving key medical/pharmaceutical facts:\n\n{transcript}"
            : $"You have an existing summary of a conversation:\n{existingSummary}\n\nUpdate the summary by incorporating these new messages. Preserve all key medical/pharmaceutical facts:\n\n{transcript}";

        var summaryOptions = chatOptions with { SystemPrompt = null, MaxTokens = 400, ThinkingEnabled = false, EnableTools = false };
        var llmAdapter = llmAdapterResolver.Resolve(LlmProviders.ResolveFromModel(chatOptions.Model));

        var response = await llmAdapter.ChatAsync(
            [LlmMessage.UserText(prompt)],
            summaryOptions,
            cancellationToken);

        return response.Content.OfType<TextBlock>().FirstOrDefault()?.Text.Trim()
               ?? existingSummary
               ?? string.Empty;
    }

    private async Task GenerateTitleAsync(Conversation conversation, string firstMessage, CancellationToken cancellationToken)
    {
        var titlePrompt = $"Generate a short title (max 6 words) for a conversation that starts with: \"{firstMessage}\". Reply with only the title, no quotes, no explanation.";
        var titleOptions = chatOptions with { SystemPrompt = null, MaxTokens = 50, ThinkingEnabled = false, EnableTools = false };
        var llmAdapter = llmAdapterResolver.Resolve(LlmProviders.ResolveFromModel(chatOptions.Model));

        var titleResponse = await llmAdapter.ChatAsync(
            [LlmMessage.UserText(titlePrompt)],
            titleOptions,
            cancellationToken);

        var title = titleResponse.Content.OfType<TextBlock>().FirstOrDefault()?.Text.Trim();

        if (!string.IsNullOrWhiteSpace(title))
        {
            conversation.Title = title;
            await conversationRepository.UpdateAsync(conversation, cancellationToken);
        }
    }

    #endregion
}
