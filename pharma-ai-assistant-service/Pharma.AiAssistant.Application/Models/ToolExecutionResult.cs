namespace Pharma.AiAssistant.Application.Models;

public sealed record ToolExecutionResult(string ToolUseId, string Output, bool IsError = false);
