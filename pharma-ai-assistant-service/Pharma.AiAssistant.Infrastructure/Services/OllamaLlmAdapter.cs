using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai;

namespace Pharma.AiAssistant.Infrastructure.Services;

public sealed class OllamaLlmAdapter(HttpClient httpClient) : ILlmAdapter
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<LlmResponse> ChatAsync(
        IList<LlmMessage> messages,
        ChatOptions options,
        CancellationToken cancellationToken = default)
    {
        var request = new OllamaChatRequest(options.Model, BuildMessages(messages, options), Stream: false);

        var response = await httpClient.PostAsJsonAsync("/api/chat", request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(cancellationToken);

        return new LlmResponse(
            [new TextBlock(result?.Message?.Content ?? "")],
            new TokenUsage(result?.PromptEvalCount ?? 0, result?.EvalCount ?? 0));
    }

    public async IAsyncEnumerable<StreamEvent> StreamAsync(
        IList<LlmMessage> messages,
        ChatOptions options,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var requestBody = new OllamaChatRequest(options.Model, BuildMessages(messages, options), Stream: true);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/chat");
        httpRequest.Content = JsonContent.Create(requestBody);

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

            if (chunk?.Done == true)
            {
                totalInputTokens = chunk.PromptEvalCount ?? 0;
                totalOutputTokens = chunk.EvalCount ?? 0;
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

    private static List<OllamaMessage> BuildMessages(IList<LlmMessage> messages, ChatOptions options)
    {
        var result = new List<OllamaMessage>();

        if (!string.IsNullOrWhiteSpace(options.SystemPrompt))
        {
            result.Add(new OllamaMessage("system", options.SystemPrompt));
        }

        foreach (var m in messages)
        {
            var text = m.Content.OfType<TextBlock>().FirstOrDefault()?.Text ?? "";
            result.Add(new OllamaMessage(m.Role, text));
        }

        return result;
    }

    private record OllamaChatRequest(string Model, List<OllamaMessage> Messages, bool Stream);

    private record OllamaMessage(string Role, string Content);

    private record OllamaChatResponse(
        OllamaMessage? Message,
        bool Done,
        [property: JsonPropertyName("prompt_eval_count")] int? PromptEvalCount,
        [property: JsonPropertyName("eval_count")] int? EvalCount
    );

    #endregion
}
