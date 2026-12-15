using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Domain.Ai;
using Pharma.AiAssistant.Domain.Ai.Messages;

namespace Pharma.AiAssistant.Application.Services;

public interface IToolExecutor
{
    Task<ToolExecutionResult> ExecuteAsync(ToolUseBlock block, CancellationToken cancellationToken = default);
}