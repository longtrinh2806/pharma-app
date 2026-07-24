namespace Pharma.AiAssistant.Domain.Ai.Messages;

public record TokenUsage(int InputTokens, int OutputTokens)
{
    public static readonly TokenUsage Zero = new(0, 0);
}
