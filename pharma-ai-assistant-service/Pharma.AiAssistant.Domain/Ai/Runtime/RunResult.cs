using Pharma.AiAssistant.Domain.Ai.Messages;

namespace Pharma.AiAssistant.Domain.Ai.Runtime;

/// <summary>
/// Aggregated result returned when an agent run completes.
/// Carried by <see cref="DoneEvent"/> at the end of a streaming run,
/// or returned directly from non-streaming RunAsync.
/// </summary>
public sealed record RunResult(
    string Output,
    IReadOnlyList<LlmMessage> NewMessages,
    TokenUsage Usage,
    int Turns)
{
    public static readonly RunResult Empty = new("", [], TokenUsage.Zero, 0);
}
