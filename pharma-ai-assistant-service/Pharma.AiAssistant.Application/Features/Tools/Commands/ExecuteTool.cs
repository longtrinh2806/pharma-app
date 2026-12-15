using System.Text.Json.Nodes;
using MediatR;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Domain.Ai;
using Pharma.AiAssistant.Domain.Ai.Messages;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.AiAssistant.Application.Features.Tools.Commands;

public static class ExecuteTool
{
    public record Command(string ToolName, JsonObject Input) : IRequest<OperationResult<ToolExecutionResult>>;

    internal sealed class Handler(IToolExecutor toolExecutor)
        : IRequestHandler<Command, OperationResult<ToolExecutionResult>>
    {
        public async Task<OperationResult<ToolExecutionResult>> Handle(Command request, CancellationToken cancellationToken)
        {
            var block = new ToolUseBlock(Guid.NewGuid().ToString(), request.ToolName, request.Input);

            var result = await toolExecutor.ExecuteAsync(block, cancellationToken);

            return OperationResult.Ok(result);
        }
    }
}