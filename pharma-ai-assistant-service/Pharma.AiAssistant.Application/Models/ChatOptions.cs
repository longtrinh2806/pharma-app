namespace Pharma.AiAssistant.Application.Models;

public record ChatOptions(
    string Model,
    int MaxTokens,
    string? SystemPrompt = null,
    int MaxTurns = 10,
    bool ThinkingEnabled = false,
    bool EnableTools = true
);
