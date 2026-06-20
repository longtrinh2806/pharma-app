using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai;

namespace Pharma.AiAssistant.Infrastructure.Services;

public sealed class StubToolExecutor : IToolExecutor
{
    public Task<ToolExecutionResult> ExecuteAsync(ToolUseBlock block, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("Tool execution — implement in Phase 2");
}
