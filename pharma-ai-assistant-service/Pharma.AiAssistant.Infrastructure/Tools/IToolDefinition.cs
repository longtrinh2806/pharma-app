using System.Text.Json.Nodes;
using Pharma.AiAssistant.Application.Models;

namespace Pharma.AiAssistant.Infrastructure.Tools;

public interface IToolDefinition
{
    string Name { get; }

    string Description { get; }

    JsonObject InputSchema { get; }

    Task<ToolExecutionResult> ExecuteAsync(string toolUseId, JsonObject input, CancellationToken cancellationToken = default);
}
