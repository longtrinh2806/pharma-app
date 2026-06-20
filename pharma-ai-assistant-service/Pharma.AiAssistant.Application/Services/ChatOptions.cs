namespace Pharma.AiAssistant.Application.Services;

public record ChatOptions(string Model, int MaxTokens, string? SystemPrompt = null, int MaxTurns = 10);