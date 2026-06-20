using Pharma.AiAssistant.Domain.Ai;

namespace Pharma.AiAssistant.Application.Services;

public interface IToolExecutor
{
    Task<ToolExecutionResult> ExecuteAsync(ToolUseBlock block, CancellationToken cancellationToken = default);
}

public sealed record ToolExecutionResult(string ToolUseId, string Output, bool IsError = false);
