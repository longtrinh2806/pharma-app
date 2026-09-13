namespace Pharma.AiAssistant.Application.MultiAgent;

/// <summary>Describes one agent "type" in the multi-agent pool (e.g. "drug-retriever", "analyst").</summary>
public sealed record AgentDefinition(string Name, string SystemPrompt);