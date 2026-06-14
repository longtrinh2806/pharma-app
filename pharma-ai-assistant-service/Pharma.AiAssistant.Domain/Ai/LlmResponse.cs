namespace Pharma.AiAssistant.Domain.Ai;

public record LlmResponse(IReadOnlyList<ContentBlock> Content, TokenUsage Usage);
