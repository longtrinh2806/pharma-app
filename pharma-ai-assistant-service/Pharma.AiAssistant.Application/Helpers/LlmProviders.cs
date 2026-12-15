namespace Pharma.AiAssistant.Application.Helpers;

public static class LlmProviders
{
    public const string Ollama = "ollama";
    public const string OpenAi = "openai";

    public static string ResolveFromModel(string model) =>
        model.StartsWith("gpt-", StringComparison.OrdinalIgnoreCase) ? OpenAi : Ollama;
}
