using System.Text.Json.Nodes;
using Pharma.AiAssistant.Application.Models;

namespace Pharma.AiAssistant.Infrastructure.Tools;

public sealed class SearchDrugTool : IToolDefinition
{
    public string Name => "search_drug";

    public string Description => "Search for pharmaceutical information about a drug by name or active ingredient.";

    public JsonObject InputSchema => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject
        {
            ["query"] = new JsonObject
            {
                ["type"] = "string",
                ["description"] = "Drug name or active ingredient to search for"
            }
        },
        ["required"] = new JsonArray { "query" }
    };

    public Task<ToolExecutionResult> ExecuteAsync(string toolUseId, JsonObject input, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("Vector search — implement in Phase 4");
}
