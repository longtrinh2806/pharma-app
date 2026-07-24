using Pharma.AiAssistant.Domain.Ai;
using Pharma.AiAssistant.Domain.Ai.Runtime;

namespace Pharma.AiAssistant.Application.Models;

public sealed record ToolExecutionResult(string ToolUseId, string Output, bool IsError = false, IReadOnlyList<Source>? Sources = null);
