using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai.Messages;
using Pharma.AiAssistant.Domain.Ai.Runtime;
using Pharma.AiAssistant.Infrastructure.Tools;
// ReSharper disable NotAccessedPositionalProperty.Local

namespace Pharma.AiAssistant.Infrastructure.Services;

public sealed class OllamaLlmAdapter(
    HttpClient httpClient,
    ToolRegistry toolRegistry,
    ILogger<OllamaLlmAdapter> logger
) : ILlmAdapter
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<LlmResponse> ChatAsync(
        IList<LlmMessage> messages,
        ChatOptions options,
        CancellationToken cancellationToken = default)
    {
        var tools = BuildTools(options);
        var request = new OllamaChatRequest(options.Model, BuildMessages(messages, options), Stream: false, tools, BuildOptions(options));

        var response = await httpClient.PostAsJsonAsync("/api/chat", request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(JsonOptions, cancellationToken);
        var usage = new TokenUsage(result?.PromptEvalCount ?? 0, result?.EvalCount ?? 0);

        // LLM muốn gọi tool
        if (result?.Message?.ToolCalls is { Count: > 0 } toolCalls)
        {
            var blocks = toolCalls.Select(ContentBlock (toolCall) => new ToolUseBlock(
                Id: Guid.NewGuid().ToString("N"),
                Name: toolCall.Function.Name,
                Input: toolCall.Function.Arguments ?? new JsonObject()
            )).ToList();

            return new LlmResponse(blocks, usage);
        }

        return new LlmResponse(
            [new TextBlock(result?.Message?.Content ?? "")],
            usage);
    }

    public async IAsyncEnumerable<StreamEvent> StreamAsync(
        IList<LlmMessage> messages,
        ChatOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var tools = BuildTools(options);
        var request = new OllamaChatRequest(options.Model, BuildMessages(messages, options), Stream: true, Tools: tools, Options: BuildOptions(options));

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/chat");
        httpRequest.Content = JsonContent.Create(request);

        using var response = await httpClient.SendAsync(
            httpRequest,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        var totalInputTokens = 0;
        var totalOutputTokens = 0;

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (string.IsNullOrEmpty(line)) continue;

            var chunk = JsonSerializer.Deserialize<OllamaChatResponse>(line, JsonOptions);

            if (chunk?.Message?.Thinking is { Length: > 0 } thinking)
            {
                yield return new ThinkingChunk(thinking);
            }

            if (chunk?.Message?.ToolCalls is { Count: > 0 } toolCalls)
            {
                foreach (var toolCall in toolCalls)
                {
                    yield return new ToolUseEvent(new ToolUseBlock(
                        Id: Guid.NewGuid().ToString("N"),
                        Name: toolCall.Function.Name,
                        Input: toolCall.Function.Arguments ?? new JsonObject()
                    ));
                }
            }

            if (chunk?.Done == true)
            {
                totalInputTokens = chunk.PromptEvalCount ?? 0;
                totalOutputTokens = chunk.EvalCount ?? 0;

                logger.LogInformation(
                    "Ollama stream done. Reason: {DoneReason}, InputTokens: {InputTokens}, OutputTokens: {OutputTokens}",
                    chunk.DoneReason, totalInputTokens, totalOutputTokens);

                break;
            }

            if (chunk?.Message?.Content is { Length: > 0 } text)
            {
                yield return new TextChunk(text);
            }
        }

        yield return new DoneEvent(new RunResult("", [], new TokenUsage(totalInputTokens, totalOutputTokens), 1));
    }

    #region Private Helpers

    private static OllamaOptions BuildOptions(ChatOptions options) => new(NumCtx: options.MaxTokens);

    private List<OllamaTool>? BuildTools(ChatOptions options)
    {
        if (!options.EnableTools) return null;

        var tools = toolRegistry.GetAll();
        if (tools.Count == 0) return null;

        return tools.Select(t => new OllamaTool(
            Type: "function",
            Function: new OllamaToolFunction(t.Name, t.Description, t.InputSchema)
        )).ToList();
    }

    private static List<OllamaMessage> BuildMessages(IList<LlmMessage> conversation, ChatOptions options)
    {
        var result = new List<OllamaMessage>();

        if (!string.IsNullOrWhiteSpace(options.SystemPrompt))
        {
            var systemContent = options.ThinkingEnabled
                ? $"<|think|>\n{options.SystemPrompt}"
                : options.SystemPrompt;

            result.Add(new OllamaMessage("system", Content: systemContent, ToolCalls: null));
        }

        foreach (var message in conversation)
        {
            // Tool results must be fed back as role "tool" so the model sees them —
            // otherwise it re-calls the same tool every turn until MaxTurns (loop).
            var toolResults = message.Content.OfType<ToolResultBlock>().ToList();
            if (toolResults.Count > 0)
            {
                foreach (var toolResult in toolResults)
                {
                    result.Add(new OllamaMessage("tool", Content: toolResult.Content, ToolCalls: null));
                }

                continue;
            }

            var text = message.Content.OfType<TextBlock>().FirstOrDefault()?.Text ?? "";

            // Preserve the assistant's tool calls so the tool results have context to attach to.
            var toolUses = message.Content.OfType<ToolUseBlock>().ToList();
            if (toolUses.Count > 0)
            {
                var calls = toolUses
                    .Select(t => new OllamaToolCall(new OllamaToolCallFunction(t.Name, t.Input)))
                    .ToList();

                result.Add(new OllamaMessage(message.Role, Content: text, ToolCalls: calls));
                continue;
            }

            result.Add(new OllamaMessage(message.Role, Content: text, ToolCalls: null));
        }

        return result;
    }

    private record OllamaChatRequest(
        string Model,
        List<OllamaMessage> Messages,
        bool Stream,
        List<OllamaTool>? Tools,
        OllamaOptions? Options = null);

    private record OllamaOptions(
        [property: JsonPropertyName("num_ctx")] int NumCtx);

    private record OllamaMessage(
        string Role,
        string? Content,
        [property: JsonPropertyName("tool_calls")] List<OllamaToolCall>? ToolCalls,
        string? Thinking = null);

    private record OllamaTool(string Type, OllamaToolFunction Function);

    private record OllamaToolFunction(string Name, string Description, JsonObject Parameters);

    private record OllamaToolCall(OllamaToolCallFunction Function);

    private record OllamaToolCallFunction(string Name, JsonObject? Arguments);

    private record OllamaChatResponse(
        OllamaMessage? Message,
        bool Done,
        [property: JsonPropertyName("prompt_eval_count")] int? PromptEvalCount,
        [property: JsonPropertyName("eval_count")] int? EvalCount,
        [property: JsonPropertyName("done_reason")] string? DoneReason
    );

    #endregion
}
