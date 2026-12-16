using Pharma.AiAssistant.Domain.Ai.Runtime;

namespace Pharma.AiAssistant.Domain.Entities;

public sealed record ToolCall(string ToolUseId, string ToolName, string? Query, IReadOnlyList<Source> Sources);
