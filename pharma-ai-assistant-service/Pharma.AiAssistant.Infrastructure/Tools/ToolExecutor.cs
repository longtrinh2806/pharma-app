using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai;
using Pharma.AiAssistant.Domain.Ai.Messages;

namespace Pharma.AiAssistant.Infrastructure.Tools;

public sealed class ToolExecutor(ToolRegistry toolRegistry) : IToolExecutor
{
    public async Task<ToolExecutionResult> ExecuteAsync(ToolUseBlock block, CancellationToken cancellationToken = default)
    {
        var tool = toolRegistry.GetByName(block.Name);

        if (tool is null)
        {
            return new ToolExecutionResult(block.Id, $"Unknown tool: {block.Name}", IsError: true);
        }

        return await tool.ExecuteAsync(block.Id, block.Input, cancellationToken);
    }
}
