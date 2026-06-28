using System.Text.Json.Nodes;
using Pharma.AiAssistant.Application.Models;

namespace Pharma.AiAssistant.Infrastructure.Tools;

public sealed class ListDrugClassesTool : IToolDefinition
{
    public string Name => "list_drug_classes";

    public string Description => "List all available drug classes in the knowledge base. Call this first when you don't know which drug class to search in.";

    public JsonObject InputSchema => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject()
    };

    public Task<ToolExecutionResult> ExecuteAsync(string toolUseId, JsonObject input, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("Qdrant list collections — implement in Phase 4");
}
