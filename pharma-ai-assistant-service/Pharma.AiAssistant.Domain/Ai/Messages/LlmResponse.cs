namespace Pharma.AiAssistant.Domain.Ai.Messages;

public record LlmResponse(IReadOnlyList<ContentBlock> Content, TokenUsage Usage);
