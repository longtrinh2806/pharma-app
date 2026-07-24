namespace Pharma.AiAssistant.Domain.Ai.Messages;

public record LlmMessage(string Role, IReadOnlyList<ContentBlock> Content)
{
    public static LlmMessage UserText(string text) => new("user", [new TextBlock(text)]);

    public static LlmMessage AssistantText(string text) => new("assistant", [new TextBlock(text)]);
}
