namespace Pharma.AiAssistant.Domain.Ai;

public record TokenUsage(int InputTokens, int OutputTokens)
{
    public static readonly TokenUsage Zero = new(0, 0);
}
