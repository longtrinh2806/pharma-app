#pragma warning disable OPENAI001 // OpenAI.Responses is still marked experimental by the SDK.
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using OpenAI.Responses;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai.Messages;
using Pharma.AiAssistant.Domain.Ai.Runtime;
using Pharma.AiAssistant.Infrastructure.Tools;

namespace Pharma.AiAssistant.Infrastructure.Services;

public sealed class OpenAiLlmAdapter(
    ResponsesClient responsesClient,
    ToolRegistry toolRegistry
) : ILlmAdapter
{
    public async Task<LlmResponse> ChatAsync(
        IList<LlmMessage> messages,
        ChatOptions options,
        CancellationToken cancellationToken = default)
    {
        var requestOptions = BuildRequestOptions(messages, options);

        var result = await responsesClient.CreateResponseAsync(requestOptions, cancellationToken);
        var response = result.Value;
        var usage = new TokenUsage(response.Usage?.InputTokenCount ?? 0, response.Usage?.OutputTokenCount ?? 0);

        var functionCalls = response.OutputItems.OfType<FunctionCallResponseItem>().ToList();
        if (functionCalls.Count > 0)
        {
            var blocks = functionCalls.Select(ContentBlock (call) => new ToolUseBlock(
                Id: call.CallId,
                Name: call.FunctionName,
                Input: ParseArguments(call.FunctionArguments?.ToString())
            )).ToList();

            return new LlmResponse(blocks, usage);
        }

        return new LlmResponse([new TextBlock(response.GetOutputText())], usage);
    }

    public async IAsyncEnumerable<StreamEvent> StreamAsync(
        IList<LlmMessage> messages,
        ChatOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var requestOptions = BuildRequestOptions(messages, options);
        requestOptions.StreamingEnabled = true;
        var inputTokens = 0;
        var outputTokens = 0;

        await foreach (var update in responsesClient.CreateResponseStreamingAsync(requestOptions, cancellationToken))
        {
            switch (update)
            {
                case StreamingResponseOutputTextDeltaUpdate textDelta:
                    yield return new TextChunk(textDelta.Delta);
                    break;

                case StreamingResponseReasoningSummaryTextDeltaUpdate reasoningDelta:
                    yield return new ThinkingChunk(reasoningDelta.Delta);
                    break;

                case StreamingResponseOutputItemDoneUpdate { Item: FunctionCallResponseItem functionCall }:
                    yield return new ToolUseEvent(new ToolUseBlock(
                        functionCall.CallId,
                        functionCall.FunctionName,
                        ParseArguments(functionCall.FunctionArguments?.ToString())
                    ));
                    break;

                case StreamingResponseCompletedUpdate completed:
                    inputTokens = completed.Response.Usage?.InputTokenCount ?? 0;
                    outputTokens = completed.Response.Usage?.OutputTokenCount ?? 0;
                    break;
            }
        }

        yield return new DoneEvent(new RunResult("", [], new TokenUsage(inputTokens, outputTokens), 1));
    }

    #region Private Helpers

    private CreateResponseOptions BuildRequestOptions(IList<LlmMessage> messages, ChatOptions options)
    {
        // GPT-5 reasons internally regardless of whether ReasoningOptions is set — omitting it
        // does NOT disable reasoning, it just leaves effort at the API default (medium), which
        // silently eats the MaxOutputTokenCount budget before any visible text is produced.
        // Must explicitly request None effort to actually get a fast, non-reasoning response
        // ('minimal' is rejected by newer models such as gpt-6-luna).
        var reasoningOptions = new ResponseReasoningOptions
        {
            ReasoningEffortLevel = options.ThinkingEnabled ? ResponseReasoningEffortLevel.Medium : ResponseReasoningEffortLevel.None
        };

        if (options.ThinkingEnabled)
        {
            reasoningOptions.ReasoningSummaryVerbosity = ResponseReasoningSummaryVerbosity.Auto;
        }

        var requestOptions = new CreateResponseOptions(options.Model, BuildInputItems(messages))
        {
            Instructions = options.SystemPrompt,
            MaxOutputTokenCount = options.MaxTokens,
            ReasoningOptions = reasoningOptions
        };

        if (options.EnableTools)
        {
            foreach (var tool in toolRegistry.GetAll())
            {
                requestOptions.Tools.Add(new FunctionTool(
                    tool.Name,
                    BinaryData.FromString(tool.InputSchema.ToJsonString()),
                    strictModeEnabled: null
                )
                {
                    FunctionDescription = tool.Description
                });
            }
        }

        return requestOptions;
    }

    private static List<ResponseItem> BuildInputItems(IList<LlmMessage> conversation)
    {
        var result = new List<ResponseItem>();

        foreach (var message in conversation)
        {
            var toolResults = message.Content.OfType<ToolResultBlock>().ToList();
            if (toolResults.Count > 0)
            {
                foreach (var toolResult in toolResults)
                {
                    result.Add(ResponseItem.CreateFunctionCallOutputItem(toolResult.ToolUseId, toolResult.Content));
                }

                continue;
            }

            var toolUses = message.Content.OfType<ToolUseBlock>().ToList();
            if (toolUses.Count > 0)
            {
                var text = message.Content.OfType<TextBlock>().FirstOrDefault()?.Text;
                if (!string.IsNullOrEmpty(text))
                {
                    result.Add(ResponseItem.CreateAssistantMessageItem(text, []));
                }

                foreach (var toolUse in toolUses)
                {
                    result.Add(ResponseItem.CreateFunctionCallItem(
                        toolUse.Id, toolUse.Name, BinaryData.FromString(toolUse.Input.ToJsonString())));
                }

                continue;
            }

            var plainText = message.Content.OfType<TextBlock>().FirstOrDefault()?.Text ?? "";
            result.Add(message.Role == "user"
                ? ResponseItem.CreateUserMessageItem(plainText)
                : ResponseItem.CreateAssistantMessageItem(plainText, []));
        }

        return result;
    }

    private static JsonObject ParseArguments(string? argumentsJson) =>
        string.IsNullOrWhiteSpace(argumentsJson) ? new JsonObject() : JsonNode.Parse(argumentsJson)!.AsObject();

    #endregion
}
